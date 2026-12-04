using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Eqlio.Core.Data.Migrations;

/// <summary>
/// The finding type is no longer part of an issue's fingerprint, so an element the engine could not decide on and
/// later found failing stays one issue. Stored fingerprints are computed again from the signature without its first
/// line (the type). Where an element was stored as two issues, one per type, they become one: the issue found last
/// is kept, with its type, status and review decision, the earliest first-seen date, and the occurrences and status
/// history of both. Signatures cut at their maximum length cannot be computed again and keep their fingerprint; the
/// next scan that finds such an element starts a new issue.
/// </summary>
public partial class _20261204062458_IssueFingerprintWithoutKind : Migration
{
    // The stored signature's maximum length when this migration was written.
    private const int SignatureMaxLength = 4000;

    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql($"""
            CREATE TEMPORARY TABLE issue_rekey ON COMMIT DROP AS
            SELECT "Id", "ProjectId", substr("Signature", strpos("Signature", E'\n') + 1) AS signature
            FROM "Issues"
            WHERE ("Signature" LIKE E'Violation\n%' OR "Signature" LIKE E'NeedsReview\n%')
              AND length("Signature") < {SignatureMaxLength};

            ALTER TABLE issue_rekey ADD COLUMN fingerprint text;
            UPDATE issue_rekey SET fingerprint = encode(sha256(convert_to(signature, 'UTF8')), 'hex');

            CREATE TEMPORARY TABLE issue_merge ON COMMIT DROP AS
            SELECT r."Id", first_value(r."Id") OVER (
                       PARTITION BY r."ProjectId", r.fingerprint ORDER BY i."LastSeenAt" DESC, i."Id" DESC) AS survivor
            FROM issue_rekey r
            JOIN "Issues" i ON i."Id" = r."Id";

            UPDATE "Issues" s
            SET "FirstSeenAt" = g.first_seen
            FROM (
                SELECT m.survivor, min(i."FirstSeenAt") AS first_seen
                FROM issue_merge m
                JOIN "Issues" i ON i."Id" = m."Id"
                GROUP BY m.survivor) g
            WHERE s."Id" = g.survivor;

            UPDATE "ScanIssues" o SET "IssueId" = m.survivor
            FROM issue_merge m
            WHERE o."IssueId" = m."Id" AND m."Id" <> m.survivor;

            UPDATE "IssueStatusChanges" c SET "IssueId" = m.survivor
            FROM issue_merge m
            WHERE c."IssueId" = m."Id" AND m."Id" <> m.survivor;

            DELETE FROM "Issues" i
            USING issue_merge m
            WHERE i."Id" = m."Id" AND m."Id" <> m.survivor;

            UPDATE "Issues" i SET "Fingerprint" = r.fingerprint, "Signature" = r.signature
            FROM issue_rekey r
            WHERE i."Id" = r."Id";

            UPDATE "ScanIssues" o SET "Fingerprint" = i."Fingerprint"
            FROM "Issues" i
            WHERE o."IssueId" = i."Id" AND o."Fingerprint" IS DISTINCT FROM i."Fingerprint";

            DROP TABLE issue_merge;
            DROP TABLE issue_rekey;
            """);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        // Puts the type back in front of the signature; issues merged on the way up stay merged.
        migrationBuilder.Sql($"""
            UPDATE "Issues"
            SET "Signature" = "Kind" || E'\n' || "Signature",
                "Fingerprint" = encode(sha256(convert_to("Kind" || E'\n' || "Signature", 'UTF8')), 'hex')
            WHERE "Signature" NOT LIKE E'Violation\n%' AND "Signature" NOT LIKE E'NeedsReview\n%'
              AND length("Kind" || E'\n' || "Signature") < {SignatureMaxLength};

            UPDATE "ScanIssues" o SET "Fingerprint" = i."Fingerprint"
            FROM "Issues" i
            WHERE o."IssueId" = i."Id" AND o."Fingerprint" IS DISTINCT FROM i."Fingerprint";
            """);
    }
}

using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;

namespace Eqlio.Core.Conformance;

/// <summary>
/// Writes a conformance report as an OpenACR file: YAML that follows the GSA's OpenACR schema 0.1.0 (see
/// <c>docs/conformance-reports.md</c>). Every text is written as a double-quoted scalar with JSON escapes, which YAML
/// reads the same way, so nothing a person entered can change the file's structure.
/// </summary>
public static class OpenAcrWriter
{
    public const string SchemaVersion = "0.1.0";

    public const string ContentType = "application/yaml; charset=utf-8";

    private static readonly JsonSerializerOptions Quoting = new() { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    /// <summary>The OpenACR term for a level.</summary>
    public static string Term(ConformanceLevel level) => level switch
    {
        ConformanceLevel.Supports => "supports",
        ConformanceLevel.PartiallySupports => "partially-supports",
        ConformanceLevel.DoesNotSupport => "does-not-support",
        ConformanceLevel.NotApplicable => "not-applicable",
        _ => "not-evaluated",
    };

    public static string Write(ConformanceView view)
    {
        var document = ConformanceDocument.From(view);
        var c = view.Content;
        var yaml = new StringBuilder(32 * 1024);
        yaml.Append("# OpenACR ").Append(SchemaVersion).Append(", written by Eqlio\n");
        Field(yaml, 0, "title", document.Title);

        yaml.Append("product:\n");
        Field(yaml, 1, "name", c.ProductName ?? string.Empty);
        Field(yaml, 1, "version", c.ProductVersion);
        Field(yaml, 1, "description", c.ProductDescription);

        // The schema requires an author with an e-mail address; without a separate author, the vendor's contact is it.
        yaml.Append("author:\n");
        if (c.AuthorEmail is not null)
        {
            Field(yaml, 1, "name", c.AuthorName);
            Field(yaml, 1, "company_name", c.AuthorCompany);
            Field(yaml, 1, "email", c.AuthorEmail);
        }
        else
        {
            Field(yaml, 1, "name", c.AuthorName ?? c.ContactName);
            Field(yaml, 1, "company_name", c.AuthorCompany ?? c.VendorName);
            Field(yaml, 1, "email", c.ContactEmail ?? string.Empty);
        }

        yaml.Append("vendor:\n");
        Field(yaml, 1, "name", c.ContactName);
        Field(yaml, 1, "company_name", c.VendorName);
        Field(yaml, 1, "email", c.ContactEmail ?? string.Empty);
        Field(yaml, 1, "phone", c.ContactPhone);
        Field(yaml, 1, "website", c.ContactUrl);

        Field(yaml, 0, "report_date", c.ReportDate?.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture));
        Field(yaml, 0, "last_modified_date", view.UpdatedAt.UtcDateTime.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture));
        Field(yaml, 0, "notes", string.Join("\n\n", new[] { document.Incomplete, document.Basis, c.Notes }.Where(n => n is not null)));
        Field(yaml, 0, "evaluation_methods_used", c.EvaluationMethods);
        Field(yaml, 0, "legal_disclaimer", c.LegalDisclaimer);

        yaml.Append("chapters:\n");
        foreach (var chapter in view.Chapters)
        {
            yaml.Append("  ").Append(chapter.Id).Append(":\n");
            var notes = document.Sections.SelectMany(s => s.Chapters).First(ch => ch.Id == chapter.Id).Notes;
            if (notes.Count > 0)
            {
                Field(yaml, 2, "notes", string.Join("\n\n", notes));
            }

            if (chapter.NotApplicable)
            {
                yaml.Append("    disabled: true\n");
                continue;
            }

            if (chapter.Rows.Count == 0)
            {
                continue;
            }

            var component = chapter.Standard == ConformanceStandard.Wcag ? "web" : "none";
            yaml.Append("    criteria:\n");
            foreach (var row in chapter.Rows)
            {
                yaml.Append("      - num: ").Append(Quote(row.Number)).Append('\n');
                yaml.Append("        components:\n");
                yaml.Append("          - name: ").Append(component).Append('\n');
                yaml.Append("            adherence:\n");
                yaml.Append("              level: ").Append(row.Level is { } level ? Term(level) : "\"\"").Append('\n');
                if (row.Remarks is { } remarks)
                {
                    yaml.Append("              notes: ").Append(Quote(remarks)).Append('\n');
                }
            }
        }

        return yaml.ToString();
    }

    private static void Field(StringBuilder yaml, int depth, string key, string? value)
    {
        if (value is null)
        {
            return;
        }

        yaml.Append(' ', depth * 2).Append(key).Append(": ").Append(Quote(value)).Append('\n');
    }

    private static string Quote(string value) => JsonSerializer.Serialize(value, Quoting);
}

using Eqlio.Core.Accounts;
using Eqlio.Core.Ai;
using Eqlio.Core.Alerts;
using Eqlio.Core.Audits;
using Eqlio.Core.Audits.Turkey;
using Eqlio.Core.Conformance;
using Eqlio.Core.Issues;
using Eqlio.Core.Organization;
using Eqlio.Core.Projects;
using Eqlio.Core.Reports;
using Eqlio.Core.Rules;
using Eqlio.Core.Scans;
using Eqlio.Core.Statements;
using Microsoft.AspNetCore.DataProtection.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace Eqlio.Core.Data;

public class EqlioDbContext(DbContextOptions<EqlioDbContext> options)
    : IdentityDbContext<EqlioUser, EqlioRole, Guid>(options), IDataProtectionKeyContext
{
    public DbSet<DataProtectionKey> DataProtectionKeys => Set<DataProtectionKey>();

    /// <summary>Drops the IP addresses of new audit log entries when the audit log is set not to keep them.</summary>
    public override async Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default)
    {
        var withAddress = ChangeTracker.Entries<SecurityEvent>()
            .Where(entry => entry.State == EntityState.Added && entry.Entity.IpAddress != null)
            .ToList();
        if (withAddress.Count > 0)
        {
            var settings = await OrganizationSettings.AsNoTracking().FirstOrDefaultAsync(cancellationToken);
            if (settings is { AuditLog.StoreIpAddresses: false })
            {
                withAddress.ForEach(entry => entry.Entity.IpAddress = null);
            }
        }

        return await base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
    }

    /// <inheritdoc cref="SaveChangesAsync(bool, CancellationToken)"/>
    public override int SaveChanges(bool acceptAllChangesOnSuccess)
    {
        var withAddress = ChangeTracker.Entries<SecurityEvent>()
            .Where(entry => entry.State == EntityState.Added && entry.Entity.IpAddress != null)
            .ToList();
        if (withAddress.Count > 0 && OrganizationSettings.AsNoTracking().FirstOrDefault() is { AuditLog.StoreIpAddresses: false })
        {
            withAddress.ForEach(entry => entry.Entity.IpAddress = null);
        }

        return base.SaveChanges(acceptAllChangesOnSuccess);
    }

    public DbSet<Project> Projects => Set<Project>();

    public DbSet<Teams.Team> Teams => Set<Teams.Team>();

    public DbSet<Teams.TeamMember> TeamMembers => Set<Teams.TeamMember>();

    public DbSet<Scan> Scans => Set<Scan>();

    public DbSet<Flows.UserFlow> UserFlows => Set<Flows.UserFlow>();

    public DbSet<ScanPage> ScanPages => Set<ScanPage>();

    public DbSet<ScanIssue> ScanIssues => Set<ScanIssue>();

    public DbSet<Issue> Issues => Set<Issue>();

    public DbSet<ScanChange> ScanChanges => Set<ScanChange>();

    public DbSet<IssueStatusChange> IssueStatusChanges => Set<IssueStatusChange>();

    public DbSet<IssueComment> IssueComments => Set<IssueComment>();

    public DbSet<RuleCatalog> RuleCatalogs => Set<RuleCatalog>();

    public DbSet<EngineRule> EngineRules => Set<EngineRule>();

    public DbSet<AiProvider> AiProviders => Set<AiProvider>();

    public DbSet<AiTaskModel> AiTaskModels => Set<AiTaskModel>();

    public DbSet<AiUsage> AiUsages => Set<AiUsage>();

    public DbSet<AiExplanation> AiExplanations => Set<AiExplanation>();

    public DbSet<AiFix> AiFixes => Set<AiFix>();

    public DbSet<Ai.Assistant.AssistantConversation> AssistantConversations => Set<Ai.Assistant.AssistantConversation>();

    public DbSet<Ai.Assistant.AssistantMessage> AssistantMessages => Set<Ai.Assistant.AssistantMessage>();

    public DbSet<Ai.AltText.AltTextSuggestion> AltTextSuggestions => Set<Ai.AltText.AltTextSuggestion>();

    public DbSet<Ai.Review.AiReviewRun> AiReviewRuns => Set<Ai.Review.AiReviewRun>();

    public DbSet<Ai.Review.AiReviewPage> AiReviewPages => Set<Ai.Review.AiReviewPage>();

    public DbSet<Ai.Review.AiReviewFinding> AiReviewFindings => Set<Ai.Review.AiReviewFinding>();

    public DbSet<Documents.ScanDocument> ScanDocuments => Set<Documents.ScanDocument>();

    public DbSet<Documents.ScanDocumentLink> ScanDocumentLinks => Set<Documents.ScanDocumentLink>();

    public DbSet<Links.ScanLink> ScanLinks => Set<Links.ScanLink>();

    public DbSet<Links.ScanLinkOccurrence> ScanLinkOccurrences => Set<Links.ScanLinkOccurrence>();

    public DbSet<Ai.Summary.ScanSummary> ScanSummaries => Set<Ai.Summary.ScanSummary>();

    public DbSet<ScanReport> ScanReports => Set<ScanReport>();
    public DbSet<Retention.CleanupRecord> CleanupRecords => Set<Retention.CleanupRecord>();

    public DbSet<AuditReport> AuditReports => Set<AuditReport>();

    public DbSet<ReportShare> ReportShares => Set<ReportShare>();

    public DbSet<AccessibilityStatement> AccessibilityStatements => Set<AccessibilityStatement>();

    public DbSet<ConformanceReport> ConformanceReports => Set<ConformanceReport>();

    public DbSet<ApiToken> ApiTokens => Set<ApiToken>();

    public DbSet<SecurityEvent> SecurityEvents => Set<SecurityEvent>();

    public DbSet<OrganizationSettings> OrganizationSettings => Set<OrganizationSettings>();

    public DbSet<ReportLogo> ReportLogos => Set<ReportLogo>();

    public DbSet<MailSettings> MailSettings => Set<MailSettings>();

    public DbSet<SingleSignOnSettings> SingleSignOnSettings => Set<SingleSignOnSettings>();
    public DbSet<SamlSettings> SamlSettings => Set<SamlSettings>();
    public DbSet<SamlAssertionUse> SamlAssertionUses => Set<SamlAssertionUse>();
    public DbSet<LdapSettings> LdapSettings => Set<LdapSettings>();

    public DbSet<Webhook> Webhooks => Set<Webhook>();

    public DbSet<WebhookDelivery> WebhookDeliveries => Set<WebhookDelivery>();

    public DbSet<Trackers.IssueTracker> IssueTrackers => Set<Trackers.IssueTracker>();

    public DbSet<Trackers.IssueTrackerLink> IssueTrackerLinks => Set<Trackers.IssueTrackerLink>();

    public DbSet<Audit> Audits => Set<Audit>();

    public DbSet<AuditSamplePage> AuditSamplePages => Set<AuditSamplePage>();

    public DbSet<AuditSampleChange> AuditSampleChanges => Set<AuditSampleChange>();

    public DbSet<AuditResult> AuditResults => Set<AuditResult>();

    public DbSet<AuditResultChange> AuditResultChanges => Set<AuditResultChange>();

    public DbSet<AuditEvidence> AuditEvidence => Set<AuditEvidence>();

    public DbSet<AuditStepResult> AuditStepResults => Set<AuditStepResult>();

    public DbSet<AuditFinding> AuditFindings => Set<AuditFinding>();

    public DbSet<AuditAssignment> AuditAssignments => Set<AuditAssignment>();

    public DbSet<AuditCriterionReview> AuditCriterionReviews => Set<AuditCriterionReview>();

    public DbSet<AuditTemplate> AuditTemplates => Set<AuditTemplate>();

    public DbSet<AuditChecklistAnswer> AuditChecklistAnswers => Set<AuditChecklistAnswer>();

    public DbSet<AuditGuidedAnswer> AuditGuidedAnswers => Set<AuditGuidedAnswer>();

    public DbSet<ScanPageInventory> ScanPageInventories => Set<ScanPageInventory>();

    public DbSet<ScanPageKeyboard> ScanPageKeyboards => Set<ScanPageKeyboard>();

    public DbSet<AuditCommissionMember> AuditCommissionMembers => Set<AuditCommissionMember>();

    public DbSet<AuditReviewTest> AuditReviewTests => Set<AuditReviewTest>();

    public DbSet<AuditTestSession> AuditTestSessions => Set<AuditTestSession>();

    public DbSet<AuditTestTask> AuditTestTasks => Set<AuditTestTask>();

    public DbSet<AuditTestFile> AuditTestFiles => Set<AuditTestFile>();

    public DbSet<SignLanguage.SignLanguageVideo> SignLanguageVideos => Set<SignLanguage.SignLanguageVideo>();

    public DbSet<SignLanguage.SignLanguageBinding> SignLanguageBindings => Set<SignLanguage.SignLanguageBinding>();

    public DbSet<Documents.AudioVersions.AudioVersion> AudioVersions => Set<Documents.AudioVersions.AudioVersion>();

    public DbSet<Documents.ContentPages.ContentPage> ContentPages => Set<Documents.ContentPages.ContentPage>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<EqlioUser>(user =>
        {
            user.Property(u => u.Role).HasConversion<string>().HasMaxLength(16);
            user.Property(u => u.InvitationHash).HasMaxLength(64);
            user.HasIndex(u => u.InvitationHash).IsUnique();
            user.Property(u => u.MailLanguage).HasMaxLength(EqlioUser.MailLanguageMaxLength);
        });

        modelBuilder.Entity<SecurityEvent>(entry =>
        {
            entry.Property(e => e.Kind).HasConversion<string>().HasMaxLength(48);
            entry.Property(e => e.ActorEmail).HasMaxLength(SecurityEvent.EmailMaxLength);
            entry.Property(e => e.TargetEmail).HasMaxLength(SecurityEvent.EmailMaxLength);
            entry.Property(e => e.Detail).HasMaxLength(SecurityEvent.DetailMaxLength);
            entry.Property(e => e.ActorTokenName).HasMaxLength(SecurityEvent.TokenNameMaxLength);
            entry.Property(e => e.IpAddress).HasMaxLength(SecurityEvent.IpAddressMaxLength);
            entry.Property(e => e.RecordType).HasMaxLength(SecurityEvent.RecordTypeMaxLength);
            entry.Property(e => e.RecordId).HasMaxLength(SecurityEvent.RecordIdMaxLength);
            entry.Property(e => e.Before).HasMaxLength(SecurityEvent.ChangeMaxLength);
            entry.Property(e => e.After).HasMaxLength(SecurityEvent.ChangeMaxLength);
            entry.HasIndex(e => e.At);
            entry.HasIndex(e => e.Kind);
        });

        modelBuilder.Entity<Project>(project =>
        {
            project.Property(p => p.Name).HasMaxLength(Project.NameMaxLength);
            project.Property(p => p.BaseUrl).HasMaxLength(ScanUrl.MaxLength);
            project.Property(p => p.DefaultLanguage).HasMaxLength(16);
            project.OwnsOne(p => p.Settings, settings => settings.ToJson());
            project.OwnsOne(p => p.Toolbar, toolbar => toolbar.ToJson());
            project.OwnsOne(p => p.Schedule, schedule => schedule.ToJson());
            project.OwnsOne(p => p.Alerts, alerts => alerts.ToJson());
            project.OwnsOne(p => p.Authentication, authentication => authentication.ToJson());
            project.OwnsOne(p => p.Retention, retention => retention.ToJson());
            project.Property(p => p.ScheduleLastOutcome).HasConversion<string>().HasMaxLength(16);
            project.HasIndex(p => p.Name);
            project.HasMany(p => p.Scans).WithOne(s => s.Project).HasForeignKey(s => s.ProjectId).OnDelete(DeleteBehavior.Cascade);
            // A team with projects cannot be deleted: its projects would become general and visible to everyone.
            project.HasOne<Teams.Team>().WithMany().HasForeignKey(p => p.TeamId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Teams.Team>(team =>
        {
            team.Property(t => t.Name).HasMaxLength(Eqlio.Core.Teams.Team.NameMaxLength);
            team.Property(t => t.SingleSignOnGroup).HasMaxLength(Eqlio.Core.Teams.Team.GroupMaxLength);
            team.Property(t => t.SingleSignOnRole).HasConversion<string>().HasMaxLength(16);
            team.HasMany(t => t.Members).WithOne().HasForeignKey(m => m.TeamId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Teams.TeamMember>(member =>
        {
            member.HasKey(m => new { m.TeamId, m.UserId });
            member.Property(m => m.Role).HasConversion<string>().HasMaxLength(16);
            member.HasIndex(m => m.UserId);
            member.HasOne<EqlioUser>().WithMany().HasForeignKey(m => m.UserId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Scan>(scan =>
        {
            scan.Property(s => s.Url).HasMaxLength(ScanUrl.MaxLength);
            scan.Property(s => s.Status).HasConversion<string>().HasMaxLength(16);
            scan.Property(s => s.Mode).HasConversion<string>().HasMaxLength(16);
            scan.Property(s => s.Trigger).HasConversion<string>().HasMaxLength(16);
            scan.Property(s => s.EngineVersion).HasMaxLength(64);
            scan.Property(s => s.Problem).HasColumnType("jsonb").HasConversion(JsonColumn.Converter<ScanProblem?>(), JsonColumn.Comparer<ScanProblem?>());
            scan.OwnsOne(s => s.Settings, settings => settings.ToJson());
            scan.Property(s => s.FlowName).HasMaxLength(Flows.FlowRules.NameMaxLength);
            scan.Property(s => s.FlowSteps).HasColumnType("jsonb")
                .HasConversion(JsonColumn.Converter<List<Flows.FlowStepResult>?>(), JsonColumn.Comparer<List<Flows.FlowStepResult>?>());
            scan.HasOne<Flows.UserFlow>().WithMany().HasForeignKey(s => s.FlowId).OnDelete(DeleteBehavior.SetNull);
            scan.HasIndex(s => s.CreatedAt);
            scan.HasIndex(s => new { s.ProjectId, s.CreatedAt });
            scan.HasIndex(s => s.Status);
            scan.HasMany(s => s.Pages).WithOne().HasForeignKey(p => p.ScanId).OnDelete(DeleteBehavior.Cascade);
            scan.HasMany(s => s.Issues).WithOne().HasForeignKey(i => i.ScanId).OnDelete(DeleteBehavior.Cascade);
            scan.HasOne<Scan>().WithMany().HasForeignKey(s => s.ComparedScanId).OnDelete(DeleteBehavior.SetNull);
            scan.Property(s => s.Archive).HasColumnType("jsonb")
                .HasConversion(JsonColumn.Converter<Retention.ScanArchive?>(), JsonColumn.Comparer<Retention.ScanArchive?>());
        });

        modelBuilder.Entity<Flows.UserFlow>(flow =>
        {
            flow.Property(f => f.Name).HasMaxLength(Flows.FlowRules.NameMaxLength);
            flow.Property(f => f.Kind).HasConversion<string>().HasMaxLength(16);
            flow.Property(f => f.Steps).HasColumnType("jsonb")
                .HasConversion(JsonColumn.Converter<List<Flows.FlowStep>>(), JsonColumn.Comparer<List<Flows.FlowStep>>());
            flow.Property(f => f.SecretNames).HasColumnType("jsonb")
                .HasConversion(JsonColumn.Converter<List<string>>(), JsonColumn.Comparer<List<string>>());
            flow.Property(f => f.SecretsOrigin).HasMaxLength(ScanUrl.MaxLength);
            flow.HasIndex(f => new { f.ProjectId, f.CreatedAt });

            // At most one sign-in flow per project.
            flow.HasIndex(f => f.ProjectId).IsUnique().HasFilter("\"Kind\" = 'SignIn'").HasDatabaseName("IX_UserFlows_ProjectId_SignIn");
            flow.HasOne<Project>().WithMany().HasForeignKey(f => f.ProjectId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<ScanChange>(change =>
        {
            change.HasKey(c => new { c.ScanId, c.IssueId });
            change.Property(c => c.Kind).HasConversion<string>().HasMaxLength(16);
            change.HasIndex(c => c.IssueId);
            change.HasOne<Scan>().WithMany().HasForeignKey(c => c.ScanId).OnDelete(DeleteBehavior.Cascade);
            change.HasOne<Issue>().WithMany().HasForeignKey(c => c.IssueId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<ScanPage>(page =>
        {
            page.Property(p => p.Url).HasMaxLength(ScanUrl.MaxLength);
            page.Property(p => p.FinalUrl).HasMaxLength(ScanUrl.MaxLength);
            page.Property(p => p.Status).HasConversion<string>().HasMaxLength(16);
            page.Property(p => p.Reason).HasConversion<string>().HasMaxLength(16);
            page.Property(p => p.Error).HasMaxLength(1000);
            page.Property(p => p.Problem).HasColumnType("jsonb").HasConversion(JsonColumn.Converter<ScanProblem?>(), JsonColumn.Comparer<ScanProblem?>());
            page.Property(p => p.ViewportProblems).HasColumnType("jsonb")
                .HasConversion(JsonColumn.Converter<List<ViewportProblem>?>(), JsonColumn.Comparer<List<ViewportProblem>?>());
            page.Property(p => p.Title).HasMaxLength(500);
            page.Property(p => p.State).HasMaxLength(Flows.FlowRules.StateMaxLength);
            page.Property(p => p.ScreenshotPath).HasMaxLength(256);
            page.HasIndex(p => new { p.ScanId, p.Url }).IsUnique();
            page.HasIndex(p => new { p.ScanId, p.Sequence });
            page.HasMany(p => p.Issues).WithOne().HasForeignKey(i => i.PageId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Documents.ScanDocument>(document =>
        {
            document.Property(d => d.Url).HasMaxLength(ScanUrl.MaxLength);
            document.Property(d => d.Type).HasConversion<string>().HasMaxLength(16);
            document.Property(d => d.Status).HasConversion<string>().HasMaxLength(16);
            document.Property(d => d.Problem).HasConversion<string>().HasMaxLength(16);
            document.Property(d => d.ContentType).HasMaxLength(Documents.ScanDocument.ContentTypeMaxLength);
            document.Property(d => d.Language).HasMaxLength(Documents.ScanDocument.LanguageMaxLength);
            document.HasIndex(d => new { d.ScanId, d.Url }).IsUnique();
            document.HasOne<Scan>().WithMany().HasForeignKey(d => d.ScanId).OnDelete(DeleteBehavior.Cascade);
            document.HasMany(d => d.Links).WithOne().HasForeignKey(l => l.DocumentId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Links.ScanLink>(link =>
        {
            link.Property(l => l.Url).HasMaxLength(ScanUrl.MaxLength);
            link.Property(l => l.FinalUrl).HasMaxLength(ScanUrl.MaxLength);
            link.Property(l => l.Status).HasConversion<string>().HasMaxLength(16);
            link.Property(l => l.Problem).HasConversion<string>().HasMaxLength(24);
            link.HasIndex(l => new { l.ScanId, l.Url }).IsUnique();
            link.HasIndex(l => new { l.ScanId, l.Status });
            link.HasOne<Scan>().WithMany().HasForeignKey(l => l.ScanId).OnDelete(DeleteBehavior.Cascade);
            link.HasMany(l => l.Occurrences).WithOne().HasForeignKey(o => o.LinkId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Links.ScanLinkOccurrence>(occurrence =>
        {
            occurrence.Property(o => o.Text).HasMaxLength(Links.ScanLinkOccurrence.TextMaxLength);
            occurrence.HasIndex(o => new { o.LinkId, o.PageId }).IsUnique();
            occurrence.HasIndex(o => o.PageId);
            occurrence.HasOne<ScanPage>().WithMany().HasForeignKey(o => o.PageId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Documents.ScanDocumentLink>(link =>
        {
            link.Property(l => l.Text).HasMaxLength(Documents.ScanDocumentLink.TextMaxLength);
            link.HasIndex(l => new { l.DocumentId, l.PageId }).IsUnique();
            link.HasIndex(l => l.PageId);
            link.HasOne<ScanPage>().WithMany().HasForeignKey(l => l.PageId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<ScanIssue>(issue =>
        {
            issue.Property(i => i.RuleId).HasMaxLength(128);
            issue.Property(i => i.Impact).HasMaxLength(16);
            issue.Property(i => i.Kind).HasConversion<string>().HasMaxLength(16);
            issue.Property(i => i.ScreenshotPath).HasMaxLength(256);
            issue.Property(i => i.BeforeScreenshotPath).HasMaxLength(256);
            issue.Property(i => i.ScreenshotSkip).HasConversion<string>().HasMaxLength(16);
            issue.Property(i => i.Fingerprint).HasMaxLength(64);
            issue.Property(i => i.ForegroundColor).HasMaxLength(ScanIssue.ColorMaxLength);
            issue.Property(i => i.BackgroundColor).HasMaxLength(ScanIssue.ColorMaxLength);
            issue.Ignore(i => i.Signature);
            issue.HasOne(i => i.Issue).WithMany(i => i.Occurrences).HasForeignKey(i => i.IssueId).OnDelete(DeleteBehavior.SetNull);
            issue.HasIndex(i => i.IssueId);
            issue.HasOne(i => i.EngineRule).WithMany().HasForeignKey(i => i.EngineRuleId).OnDelete(DeleteBehavior.Restrict);
            issue.HasIndex(i => new { i.ScanId, i.RuleId });
            issue.HasIndex(i => i.PageId);
        });

        modelBuilder.Entity<Issue>(issue =>
        {
            issue.Property(i => i.Fingerprint).HasMaxLength(64);
            issue.Property(i => i.Signature).HasMaxLength(Issue.SignatureMaxLength);
            issue.Property(i => i.RuleId).HasMaxLength(128);
            issue.Property(i => i.Kind).HasConversion<string>().HasMaxLength(16);
            issue.Property(i => i.Status).HasConversion<string>().HasMaxLength(16).HasDefaultValue(IssueStatus.Open).HasSentinel((IssueStatus)(-1));
            issue.Property(i => i.Note).HasMaxLength(Issue.NoteMaxLength);
            issue.Property(i => i.Review).HasConversion<string>().HasMaxLength(16);
            issue.HasIndex(i => new { i.ProjectId, i.Fingerprint }).IsUnique();
            issue.HasIndex(i => new { i.ProjectId, i.Status });
            issue.HasMany(i => i.StatusChanges).WithOne().HasForeignKey(c => c.IssueId).OnDelete(DeleteBehavior.Cascade);
            issue.HasOne<Project>().WithMany().HasForeignKey(i => i.ProjectId).OnDelete(DeleteBehavior.Cascade);
            issue.HasOne<Scan>().WithMany().HasForeignKey(i => i.LastScanId).OnDelete(DeleteBehavior.SetNull);
            issue.Property(i => i.Source).HasConversion<string>().HasMaxLength(16).HasDefaultValue(IssueSource.Scan).HasSentinel((IssueSource)(-1));
            issue.Property(i => i.Criterion).HasMaxLength(16);
            issue.Property(i => i.Title).HasMaxLength(Issue.TitleMaxLength);
            issue.Property(i => i.PageUrl).HasMaxLength(ScanUrl.MaxLength);
            issue.Property(i => i.Selector).HasMaxLength(Issue.SelectorMaxLength);
            issue.Property(i => i.Impact).HasMaxLength(16);
            issue.HasIndex(i => new { i.ProjectId, i.Source });
            issue.HasOne<Audit>().WithMany().HasForeignKey(i => i.AuditId).OnDelete(DeleteBehavior.SetNull);
            issue.HasOne<EqlioUser>().WithMany().HasForeignKey(i => i.AssigneeId).OnDelete(DeleteBehavior.SetNull);
            issue.HasIndex(i => new { i.AssigneeId, i.Status });
            issue.HasOne<AuditTestSession>().WithMany().HasForeignKey(i => i.TestSessionId).OnDelete(DeleteBehavior.SetNull);
            issue.HasOne<Ai.Review.AiReviewFinding>().WithMany().HasForeignKey(i => i.AiReviewFindingId).OnDelete(DeleteBehavior.SetNull);
            issue.Property(i => i.AiReview).HasConversion<string>().HasMaxLength(16);
            issue.HasOne<AuditTestTask>().WithMany().HasForeignKey(i => i.TestTaskId).OnDelete(DeleteBehavior.SetNull);
        });

        modelBuilder.Entity<IssueComment>(comment =>
        {
            comment.Property(c => c.Body).HasMaxLength(IssueComment.BodyMaxLength);
            comment.HasIndex(c => new { c.IssueId, c.CreatedAt });
            comment.HasOne<Issue>().WithMany().HasForeignKey(c => c.IssueId).OnDelete(DeleteBehavior.Cascade);
            comment.HasOne<EqlioUser>().WithMany().HasForeignKey(c => c.AuthorId).OnDelete(DeleteBehavior.SetNull);
        });

        modelBuilder.Entity<IssueStatusChange>(change =>
        {
            change.Property(c => c.FromStatus).HasConversion<string>().HasMaxLength(16);
            change.Property(c => c.ToStatus).HasConversion<string>().HasMaxLength(16);
            change.Property(c => c.Cause).HasConversion<string>().HasMaxLength(16);
            change.Property(c => c.Note).HasMaxLength(Issue.NoteMaxLength);
            change.Property(c => c.Review).HasConversion<string>().HasMaxLength(16);
            change.HasIndex(c => new { c.IssueId, c.ChangedAt });
            change.HasOne<EqlioUser>().WithMany().HasForeignKey(c => c.UserId).OnDelete(DeleteBehavior.SetNull);
            change.HasOne<EqlioUser>().WithMany().HasForeignKey(c => c.FromAssigneeId).OnDelete(DeleteBehavior.SetNull);
            change.HasOne<EqlioUser>().WithMany().HasForeignKey(c => c.ToAssigneeId).OnDelete(DeleteBehavior.SetNull);
            change.HasOne<Scan>().WithMany().HasForeignKey(c => c.ScanId).OnDelete(DeleteBehavior.SetNull);
        });

        modelBuilder.Entity<RuleCatalog>(catalog =>
        {
            catalog.HasKey(c => c.EngineVersion);
            catalog.Property(c => c.EngineVersion).HasMaxLength(64);
            catalog.HasMany(c => c.Rules).WithOne().HasForeignKey(r => r.EngineVersion).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<EngineRule>(rule =>
        {
            rule.Property(r => r.EngineVersion).HasMaxLength(64);
            rule.Property(r => r.RuleId).HasMaxLength(128);
            rule.Property(r => r.Impact).HasMaxLength(16);
            rule.HasIndex(r => new { r.EngineVersion, r.RuleId }).IsUnique();
            rule.Ignore(r => r.Runnable);
        });

        modelBuilder.Entity<AiProvider>(provider =>
        {
            provider.Property(p => p.Name).HasMaxLength(AiProvider.NameMaxLength);
            provider.Property(p => p.Kind).HasConversion<string>().HasMaxLength(32);
            provider.Property(p => p.BaseUrl).HasMaxLength(AiProvider.BaseUrlMaxLength);
            provider.HasIndex(p => p.Name).IsUnique();
        });

        modelBuilder.Entity<AiTaskModel>(model =>
        {
            model.HasKey(m => m.Task);
            model.Property(m => m.Task).HasConversion<string>().HasMaxLength(32);
            model.Property(m => m.Model).HasMaxLength(AiTaskModel.ModelMaxLength);
            model.HasOne(m => m.Provider).WithMany().HasForeignKey(m => m.ProviderId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<ApiToken>(token =>
        {
            token.Property(t => t.Name).HasMaxLength(ApiToken.NameMaxLength);
            token.Property(t => t.Hash).HasMaxLength(64);
            token.Property(t => t.Hint).HasMaxLength(ApiToken.HintLength);
            token.Property(t => t.Scope).HasConversion<string>().HasMaxLength(16);
            token.HasIndex(t => t.Hash).IsUnique();
            token.HasIndex(t => new { t.UserId, t.CreatedAt });
            token.HasOne(t => t.User).WithMany().HasForeignKey(t => t.UserId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<AiUsage>(usage =>
        {
            usage.Property(u => u.ProviderName).HasMaxLength(AiProvider.NameMaxLength);
            usage.Property(u => u.Task).HasConversion<string>().HasMaxLength(32);
            usage.Property(u => u.Model).HasMaxLength(AiTaskModel.ModelMaxLength);
            usage.Property(u => u.Error).HasMaxLength(AiUsage.ErrorMaxLength);
            usage.HasIndex(u => u.StartedAt);
            usage.HasOne<AiProvider>().WithMany().HasForeignKey(u => u.ProviderId).OnDelete(DeleteBehavior.SetNull);
            usage.HasOne<EqlioUser>().WithMany().HasForeignKey(u => u.UserId).OnDelete(DeleteBehavior.SetNull);
            usage.HasIndex(u => new { u.UserId, u.Task, u.StartedAt });
        });

        modelBuilder.Entity<Ai.Assistant.AssistantConversation>(conversation =>
        {
            conversation.Property(c => c.Title).HasMaxLength(Ai.Assistant.AssistantConversation.TitleMaxLength);
            conversation.HasIndex(c => new { c.ProjectId, c.UserId, c.UpdatedAt });
            conversation.HasIndex(c => c.UpdatedAt);
            conversation.HasOne<Project>().WithMany().HasForeignKey(c => c.ProjectId).OnDelete(DeleteBehavior.Cascade);
            conversation.HasOne<EqlioUser>().WithMany().HasForeignKey(c => c.UserId).OnDelete(DeleteBehavior.Cascade);
            conversation.HasMany(c => c.Messages).WithOne().HasForeignKey(m => m.ConversationId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Ai.Assistant.AssistantMessage>(message =>
        {
            message.Property(m => m.Role).HasMaxLength(16);
            message.Property(m => m.Text).HasMaxLength(Ai.Assistant.AssistantMessage.TextMaxLength);
            message.Property(m => m.Model).HasMaxLength(AiTaskModel.ModelMaxLength);
            message.HasIndex(m => new { m.ConversationId, m.Id });
        });

        modelBuilder.Entity<AiExplanation>(explanation =>
        {
            explanation.Property(e => e.RuleId).HasMaxLength(AiExplanation.RuleIdMaxLength);
            explanation.Property(e => e.ElementSignature).HasMaxLength(64);
            explanation.Property(e => e.Language).HasMaxLength(16);
            explanation.Property(e => e.Model).HasMaxLength(AiTaskModel.ModelMaxLength);
            explanation.Property(e => e.Text).HasMaxLength(AiExplanation.TextMaxLength);
            explanation.Property(e => e.EngineVersion).HasMaxLength(32);
            explanation.HasIndex(e => new { e.RuleId, e.ElementSignature, e.Language, e.ProviderId, e.Model, e.PromptVersion, e.EngineVersion })
                .IsUnique();
            explanation.HasOne<AiProvider>().WithMany().HasForeignKey(e => e.ProviderId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<AiFix>(fix =>
        {
            fix.Property(f => f.RuleId).HasMaxLength(AiFix.RuleIdMaxLength);
            fix.Property(f => f.ElementSignature).HasMaxLength(64);
            fix.Property(f => f.Language).HasMaxLength(16);
            fix.Property(f => f.Model).HasMaxLength(AiTaskModel.ModelMaxLength);
            fix.Property(f => f.OriginalHtml).HasMaxLength(AiFix.HtmlMaxLength);
            fix.Property(f => f.FixedHtml).HasMaxLength(AiFix.HtmlMaxLength);
            fix.Property(f => f.Rationale).HasMaxLength(AiFix.RationaleMaxLength);
            fix.Property(f => f.CheckStatus).HasConversion<string>().HasMaxLength(32);
            fix.Property(f => f.CheckMessage).HasMaxLength(AiFix.MessageMaxLength);
            fix.Property(f => f.CheckEngineVersion).HasMaxLength(32);
            // Not unique: a fix waiting for its check sits next to the stored one until it replaces it.
            fix.Property(f => f.EngineVersion).HasMaxLength(32);
            fix.HasIndex(f => new { f.RuleId, f.ElementSignature, f.Language, f.ProviderId, f.Model, f.PromptVersion, f.EngineVersion });
            fix.HasOne<AiProvider>().WithMany().HasForeignKey(f => f.ProviderId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<OrganizationSettings>(settings =>
        {
            settings.Property(s => s.Id).ValueGeneratedNever();
            settings.OwnsOne(s => s.Appearance, appearance => appearance.ToJson());
            settings.OwnsOne(s => s.Retention, retention => retention.ToJson());
            settings.OwnsOne(s => s.Digest, digest => digest.ToJson());
            settings.OwnsOne(s => s.AuditLog, auditLog => auditLog.ToJson());
            settings.OwnsOne(s => s.Assistant, assistant => assistant.ToJson());
            settings.OwnsOne(s => s.AiReview, review => review.ToJson());
            settings.Property(s => s.ReportOrganisationName).HasMaxLength(ReportLogoRules.MaxOrganisationNameLength);
        });

        modelBuilder.Entity<ReportLogo>(logo =>
        {
            logo.Property(l => l.ContentType).HasMaxLength(32);
            logo.Property(l => l.AltText).HasMaxLength(ReportLogoRules.MaxAltTextLength);
            // One logo for the installation (no project) and one for each project.
            logo.HasIndex(l => l.ProjectId).IsUnique().AreNullsDistinct(false);
            logo.HasOne<Project>().WithMany().HasForeignKey(l => l.ProjectId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Retention.CleanupRecord>(record =>
        {
            record.Property(r => r.Kind).HasConversion<string>().HasMaxLength(16);
            record.HasIndex(r => r.At);
            record.HasOne<Project>().WithMany().HasForeignKey(r => r.ProjectId).OnDelete(DeleteBehavior.SetNull);
            record.HasOne<EqlioUser>().WithMany().HasForeignKey(r => r.UserId).OnDelete(DeleteBehavior.SetNull);
        });

        modelBuilder.Entity<MailSettings>(settings =>
        {
            settings.Property(s => s.Id).ValueGeneratedNever();
            settings.Property(s => s.Host).HasMaxLength(Alerts.MailSettings.HostMaxLength);
            settings.Property(s => s.Security).HasConversion<string>().HasMaxLength(16);
            settings.Property(s => s.UserName).HasMaxLength(Alerts.MailSettings.UserNameMaxLength);
            settings.Property(s => s.FromAddress).HasMaxLength(Alerts.MailSettings.AddressMaxLength);
            settings.Property(s => s.FromName).HasMaxLength(Alerts.MailSettings.NameMaxLength);
        });

        modelBuilder.Entity<SingleSignOnSettings>(settings =>
        {
            settings.Property(s => s.Id).ValueGeneratedNever();
            settings.Property(s => s.DiscoveryUrl).HasMaxLength(Accounts.SingleSignOnSettings.UrlMaxLength);
            settings.Property(s => s.ClientId).HasMaxLength(Accounts.SingleSignOnSettings.ClientIdMaxLength);
            settings.Property(s => s.Scopes).HasMaxLength(Accounts.SingleSignOnSettings.ScopesMaxLength);
            settings.Property(s => s.SignUp).HasConversion<string>().HasMaxLength(16);
            settings.Property(s => s.RoleClaim).HasMaxLength(Accounts.SingleSignOnSettings.ClaimMaxLength);
            settings.Property(s => s.AllowedDomains).HasColumnType("jsonb")
                .HasConversion(JsonColumn.Converter<List<string>>(), JsonColumn.Comparer<List<string>>());
            settings.Property(s => s.RoleMappings).HasColumnType("jsonb")
                .HasConversion(JsonColumn.Converter<List<SingleSignOnRoleMapping>>(), JsonColumn.Comparer<List<SingleSignOnRoleMapping>>());
        });

        modelBuilder.Entity<SamlSettings>(settings =>
        {
            settings.Property(s => s.Id).ValueGeneratedNever();
            settings.Property(s => s.MetadataUrl).HasMaxLength(Accounts.SamlSettings.UrlMaxLength);
            settings.Property(s => s.IdpEntityId).HasMaxLength(Accounts.SamlSettings.EntityIdMaxLength);
            settings.Property(s => s.EmailAttribute).HasMaxLength(Accounts.SamlSettings.AttributeMaxLength);
            settings.Property(s => s.NameAttribute).HasMaxLength(Accounts.SamlSettings.AttributeMaxLength);
            settings.Property(s => s.RoleAttribute).HasMaxLength(Accounts.SamlSettings.AttributeMaxLength);
            settings.Property(s => s.SignUp).HasConversion<string>().HasMaxLength(16);
            settings.Property(s => s.AllowedDomains).HasColumnType("jsonb")
                .HasConversion(JsonColumn.Converter<List<string>>(), JsonColumn.Comparer<List<string>>());
            settings.Property(s => s.RoleMappings).HasColumnType("jsonb")
                .HasConversion(JsonColumn.Converter<List<SingleSignOnRoleMapping>>(), JsonColumn.Comparer<List<SingleSignOnRoleMapping>>());
        });

        modelBuilder.Entity<LdapSettings>(settings =>
        {
            settings.Property(s => s.Id).ValueGeneratedNever();
            settings.Property(s => s.Host).HasMaxLength(Accounts.LdapSettings.HostMaxLength);
            settings.Property(s => s.Security).HasConversion<string>().HasMaxLength(16);
            settings.Property(s => s.TrustedCertificate).HasMaxLength(Accounts.LdapSettings.CertificateMaxLength);
            settings.Property(s => s.BindDn).HasMaxLength(Accounts.LdapSettings.DnMaxLength);
            settings.Property(s => s.SearchBase).HasMaxLength(Accounts.LdapSettings.DnMaxLength);
            settings.Property(s => s.UserFilter).HasMaxLength(Accounts.LdapSettings.FilterMaxLength);
            settings.Property(s => s.EmailAttribute).HasMaxLength(Accounts.LdapSettings.AttributeMaxLength);
            settings.Property(s => s.NameAttribute).HasMaxLength(Accounts.LdapSettings.AttributeMaxLength);
            settings.Property(s => s.GroupSource).HasConversion<string>().HasMaxLength(16);
            settings.Property(s => s.GroupAttribute).HasMaxLength(Accounts.LdapSettings.AttributeMaxLength);
            settings.Property(s => s.GroupSearchBase).HasMaxLength(Accounts.LdapSettings.DnMaxLength);
            settings.Property(s => s.GroupFilter).HasMaxLength(Accounts.LdapSettings.FilterMaxLength);
            settings.Property(s => s.SignUp).HasConversion<string>().HasMaxLength(16);
            settings.Property(s => s.AllowedDomains).HasColumnType("jsonb")
                .HasConversion(JsonColumn.Converter<List<string>>(), JsonColumn.Comparer<List<string>>());
            settings.Property(s => s.RoleMappings).HasColumnType("jsonb")
                .HasConversion(JsonColumn.Converter<List<SingleSignOnRoleMapping>>(), JsonColumn.Comparer<List<SingleSignOnRoleMapping>>());
        });

        modelBuilder.Entity<SamlAssertionUse>(use =>
        {
            use.Property(u => u.Id).HasMaxLength(SamlAssertionUse.IdMaxLength);
            use.HasIndex(u => u.ExpiresAt);
        });

        modelBuilder.Entity<Webhook>(webhook =>
        {
            webhook.Property(w => w.Url).HasMaxLength(Webhook.UrlMaxLength);
            webhook.Property(w => w.Kind).HasConversion<string>().HasMaxLength(16).HasDefaultValue(WebhookKind.Webhook).HasSentinel((WebhookKind)(-1));
            webhook.HasIndex(w => w.ProjectId);
            webhook.HasOne<Project>().WithMany().HasForeignKey(w => w.ProjectId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<WebhookDelivery>(delivery =>
        {
            delivery.Property(d => d.Event).HasMaxLength(32);
            delivery.Property(d => d.Status).HasConversion<string>().HasMaxLength(16);
            delivery.Property(d => d.Error).HasMaxLength(WebhookDelivery.ErrorMaxLength);
            delivery.HasIndex(d => new { d.WebhookId, d.CreatedAt });
            delivery.HasOne<Webhook>().WithMany().HasForeignKey(d => d.WebhookId).OnDelete(DeleteBehavior.Cascade);
            delivery.HasOne<Scan>().WithMany().HasForeignKey(d => d.ScanId).OnDelete(DeleteBehavior.SetNull);
        });

        modelBuilder.Entity<Trackers.IssueTracker>(tracker =>
        {
            tracker.Property(t => t.Kind).HasConversion<string>().HasMaxLength(16);
            tracker.Property(t => t.BaseUrl).HasMaxLength(Trackers.IssueTracker.UrlMaxLength);
            tracker.Property(t => t.Target).HasMaxLength(Trackers.IssueTracker.TargetMaxLength);
            tracker.Property(t => t.UserName).HasMaxLength(Trackers.IssueTracker.UserNameMaxLength);
            tracker.Property(t => t.IssueType).HasMaxLength(Trackers.IssueTracker.IssueTypeMaxLength);
            tracker.Property(t => t.OnFixed).HasConversion<string>().HasMaxLength(16);
            tracker.Property(t => t.Labels).HasColumnType("jsonb")
                .HasConversion(JsonColumn.Converter<List<string>>(), JsonColumn.Comparer<List<string>>());
            tracker.Property(t => t.Assignees).HasColumnType("jsonb")
                .HasConversion(JsonColumn.Converter<List<Trackers.IssueTrackerAssignee>>(), JsonColumn.Comparer<List<Trackers.IssueTrackerAssignee>>());
            tracker.HasIndex(t => t.ProjectId).IsUnique();
            tracker.HasOne<Project>().WithMany().HasForeignKey(t => t.ProjectId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Trackers.IssueTrackerLink>(link =>
        {
            link.Property(l => l.Kind).HasConversion<string>().HasMaxLength(16);
            link.Property(l => l.Status).HasConversion<string>().HasMaxLength(16);
            link.Property(l => l.FixStatus).HasConversion<string>().HasMaxLength(16);
            link.Property(l => l.ExternalId).HasMaxLength(Trackers.IssueTrackerLink.ExternalIdMaxLength);
            link.Property(l => l.Url).HasMaxLength(Trackers.IssueTracker.UrlMaxLength * 2);
            link.Property(l => l.Error).HasMaxLength(Trackers.IssueTrackerLink.ErrorMaxLength);

            // One link per issue: an issue is never opened twice in a tracker.
            link.HasIndex(l => l.IssueId).IsUnique();
            link.HasIndex(l => new { l.ProjectId, l.Status });
            link.HasOne<Issue>().WithMany().HasForeignKey(l => l.IssueId).OnDelete(DeleteBehavior.Cascade);
            link.HasOne<Project>().WithMany().HasForeignKey(l => l.ProjectId).OnDelete(DeleteBehavior.Cascade);
            link.HasOne<Trackers.IssueTracker>().WithMany().HasForeignKey(l => l.TrackerId).OnDelete(DeleteBehavior.SetNull);
            link.HasOne<EqlioUser>().WithMany().HasForeignKey(l => l.CreatedById).OnDelete(DeleteBehavior.SetNull);
        });

        modelBuilder.Entity<Audit>(audit =>
        {
            audit.Property(a => a.Name).HasMaxLength(Audit.NameMaxLength);
            audit.Property(a => a.WcagVersion).HasMaxLength(8);
            audit.Property(a => a.WcagLevel).HasMaxLength(8);
            audit.Property(a => a.Auditor).HasMaxLength(Audit.AuditorMaxLength);
            audit.Property(a => a.Status).HasConversion<string>().HasMaxLength(16);
            audit.Property(a => a.Standard).HasConversion<string>().HasMaxLength(16).HasDefaultValue(AuditStandard.Wcag).HasSentinel((AuditStandard)(-1));
            audit.Property(a => a.ChecklistVersion).HasMaxLength(32);
            audit.Property(a => a.Platform).HasConversion<string>().HasMaxLength(16).HasDefaultValue(AuditPlatform.Web).HasSentinel((AuditPlatform)(-1));
            audit.Property(a => a.Institution).HasMaxLength(Audit.InstitutionMaxLength);
            audit.Ignore(a => a.SampleFrozen);
            audit.HasIndex(a => new { a.ProjectId, a.CreatedAt });
            audit.HasOne<Project>().WithMany().HasForeignKey(a => a.ProjectId).OnDelete(DeleteBehavior.Cascade);
            audit.HasOne<Scan>().WithMany().HasForeignKey(a => a.SampleScanId).OnDelete(DeleteBehavior.SetNull);
            audit.HasOne<EqlioUser>().WithMany().HasForeignKey(a => a.SampleFrozenBy).OnDelete(DeleteBehavior.SetNull);
            audit.HasOne<EqlioUser>().WithMany().HasForeignKey(a => a.LockedBy).OnDelete(DeleteBehavior.SetNull);
            audit.Property(a => a.Round).HasDefaultValue(1).HasSentinel(0);
            audit.HasOne<Audit>().WithMany().HasForeignKey(a => a.PreviousAuditId).OnDelete(DeleteBehavior.SetNull);
            audit.Ignore(a => a.Locked);
            audit.HasMany(a => a.SamplePages).WithOne().HasForeignKey(p => p.AuditId).OnDelete(DeleteBehavior.Cascade);
            audit.HasMany(a => a.SampleChanges).WithOne().HasForeignKey(c => c.AuditId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<AuditSamplePage>(page =>
        {
            page.Property(p => p.Url).HasMaxLength(ScanUrl.MaxLength);
            page.Property(p => p.Title).HasMaxLength(AuditSamplePage.TitleMaxLength);
            page.Property(p => p.Note).HasMaxLength(AuditSamplePage.NoteMaxLength);
            page.Property(p => p.PageType).HasConversion<string>().HasMaxLength(32);
            page.Property(p => p.Reason).HasConversion<string>().HasMaxLength(16);
            page.HasIndex(p => new { p.AuditId, p.Url }).IsUnique();
        });

        modelBuilder.Entity<AuditSampleChange>(change =>
        {
            change.Property(c => c.Url).HasMaxLength(ScanUrl.MaxLength);
            change.Property(c => c.Kind).HasConversion<string>().HasMaxLength(16);
            change.Property(c => c.PageType).HasConversion<string>().HasMaxLength(32);
            change.Property(c => c.Reason).HasConversion<string>().HasMaxLength(16);
            change.HasIndex(c => new { c.AuditId, c.ChangedAt });
            change.HasOne<EqlioUser>().WithMany().HasForeignKey(c => c.UserId).OnDelete(DeleteBehavior.SetNull);
        });

        modelBuilder.Entity<AuditResult>(result =>
        {
            result.Property(r => r.Criterion).HasMaxLength(16);
            result.Property(r => r.PageUrl).HasMaxLength(ScanUrl.MaxLength);
            result.Property(r => r.Outcome).HasConversion<string>().HasMaxLength(16);
            result.Property(r => r.Note).HasMaxLength(AuditResult.NoteMaxLength);
            result.HasIndex(r => new { r.AuditId, r.Criterion, r.PageUrl }).IsUnique().AreNullsDistinct(false);
            result.Property(r => r.Version).IsConcurrencyToken();
            result.HasOne<Audit>().WithMany().HasForeignKey(r => r.AuditId).OnDelete(DeleteBehavior.Cascade);
            result.HasOne<EqlioUser>().WithMany().HasForeignKey(r => r.UpdatedBy).OnDelete(DeleteBehavior.SetNull);
        });

        modelBuilder.Entity<AuditResultChange>(change =>
        {
            change.Property(c => c.Criterion).HasMaxLength(16);
            change.Property(c => c.PageUrl).HasMaxLength(ScanUrl.MaxLength);
            change.Property(c => c.Outcome).HasConversion<string>().HasMaxLength(16);
            change.HasIndex(c => new { c.AuditId, c.Criterion, c.ChangedAt });
            change.HasOne<Audit>().WithMany().HasForeignKey(c => c.AuditId).OnDelete(DeleteBehavior.Cascade);
            change.HasOne<EqlioUser>().WithMany().HasForeignKey(c => c.UserId).OnDelete(DeleteBehavior.SetNull);
        });

        modelBuilder.Entity<AuditEvidence>(evidence =>
        {
            evidence.Property(e => e.Criterion).HasMaxLength(16);
            evidence.Property(e => e.PageUrl).HasMaxLength(ScanUrl.MaxLength);
            evidence.Property(e => e.Kind).HasConversion<string>().HasMaxLength(16);
            evidence.Property(e => e.Value).HasMaxLength(Eqlio.Core.Audits.AuditEvidence.ValueMaxLength);
            evidence.Property(e => e.Note).HasMaxLength(Eqlio.Core.Audits.AuditEvidence.NoteMaxLength);
            evidence.Property(e => e.FilePath).HasMaxLength(256);
            evidence.Property(e => e.Step).HasMaxLength(AuditStepResult.StepMaxLength);
            evidence.Property(e => e.ContentType).HasMaxLength(64);
            evidence.HasIndex(e => new { e.AuditId, e.Criterion });
            evidence.HasOne<Audit>().WithMany().HasForeignKey(e => e.AuditId).OnDelete(DeleteBehavior.Cascade);
            evidence.HasOne<EqlioUser>().WithMany().HasForeignKey(e => e.CreatedBy).OnDelete(DeleteBehavior.SetNull);
        });

        modelBuilder.Entity<AuditStepResult>(result =>
        {
            result.Property(r => r.Criterion).HasMaxLength(16);
            result.Property(r => r.PageUrl).HasMaxLength(ScanUrl.MaxLength);
            result.Property(r => r.Step).HasMaxLength(AuditStepResult.StepMaxLength);
            result.Property(r => r.Outcome).HasConversion<string>().HasMaxLength(16);
            result.Property(r => r.Note).HasMaxLength(AuditResult.NoteMaxLength);
            result.Property(r => r.Version).IsConcurrencyToken();
            result.HasIndex(r => new { r.AuditId, r.Criterion, r.PageUrl, r.Step }).IsUnique().AreNullsDistinct(false);
            result.HasOne<Audit>().WithMany().HasForeignKey(r => r.AuditId).OnDelete(DeleteBehavior.Cascade);
            result.HasOne<EqlioUser>().WithMany().HasForeignKey(r => r.UpdatedBy).OnDelete(DeleteBehavior.SetNull);
        });

        modelBuilder.Entity<AuditFinding>(finding =>
        {
            finding.Property(f => f.Criterion).HasMaxLength(16);
            finding.Property(f => f.Title).HasMaxLength(AuditFinding.TitleMaxLength);
            finding.Property(f => f.Severity).HasMaxLength(16);
            finding.Property(f => f.AffectedUsers).HasColumnType("jsonb")
                .HasConversion(JsonColumn.Converter<List<string>>(), JsonColumn.Comparer<List<string>>());
            finding.Property(f => f.StepsToReproduce).HasMaxLength(AuditFinding.TextMaxLength);
            finding.Property(f => f.Recommendation).HasMaxLength(AuditFinding.TextMaxLength);
            finding.Property(f => f.Pages).HasColumnType("jsonb")
                .HasConversion(JsonColumn.Converter<List<string>>(), JsonColumn.Comparer<List<string>>());
            finding.Property(f => f.Retest).HasConversion<string>().HasMaxLength(16);
            finding.Property(f => f.Version).IsConcurrencyToken();
            finding.HasIndex(f => new { f.AuditId, f.Criterion });
            finding.HasOne<Audit>().WithMany().HasForeignKey(f => f.AuditId).OnDelete(DeleteBehavior.Cascade);
            finding.HasOne<AuditFinding>().WithMany().HasForeignKey(f => f.PreviousId).OnDelete(DeleteBehavior.SetNull);
            finding.HasOne<EqlioUser>().WithMany().HasForeignKey(f => f.CreatedBy).OnDelete(DeleteBehavior.SetNull);
            finding.HasOne<EqlioUser>().WithMany().HasForeignKey(f => f.UpdatedBy).OnDelete(DeleteBehavior.SetNull);
        });

        modelBuilder.Entity<AuditAssignment>(assignment =>
        {
            assignment.Property(a => a.Criterion).HasMaxLength(16);
            assignment.Property(a => a.PageUrl).HasMaxLength(ScanUrl.MaxLength);
            assignment.HasIndex(a => new { a.AuditId, a.Criterion, a.PageUrl }).IsUnique().AreNullsDistinct(false);
            assignment.HasOne<Audit>().WithMany().HasForeignKey(a => a.AuditId).OnDelete(DeleteBehavior.Cascade);
            assignment.HasOne<EqlioUser>().WithMany().HasForeignKey(a => a.UserId).OnDelete(DeleteBehavior.Cascade);
            assignment.HasOne<EqlioUser>().WithMany().HasForeignKey(a => a.AssignedBy).OnDelete(DeleteBehavior.SetNull);
        });

        modelBuilder.Entity<AuditCriterionReview>(review =>
        {
            review.Property(r => r.Criterion).HasMaxLength(16);
            review.HasIndex(r => new { r.AuditId, r.Criterion }).IsUnique();
            review.HasOne<Audit>().WithMany().HasForeignKey(r => r.AuditId).OnDelete(DeleteBehavior.Cascade);
            review.HasOne<EqlioUser>().WithMany().HasForeignKey(r => r.ReviewedBy).OnDelete(DeleteBehavior.SetNull);
        });

        modelBuilder.Entity<AuditTemplate>(template =>
        {
            template.Property(t => t.Name).HasMaxLength(AuditTemplate.NameMaxLength);
            template.Property(t => t.Standard).HasConversion<string>().HasMaxLength(16);
            template.Property(t => t.WcagVersion).HasMaxLength(8);
            template.Property(t => t.WcagLevel).HasMaxLength(8);
            template.Property(t => t.ChecklistVersion).HasMaxLength(32);
            template.Property(t => t.Platform).HasConversion<string>().HasMaxLength(16);
            template.HasIndex(t => t.Name).IsUnique();
            template.HasOne<EqlioUser>().WithMany().HasForeignKey(t => t.CreatedBy).OnDelete(DeleteBehavior.SetNull);
        });

        modelBuilder.Entity<AuditGuidedAnswer>(answer =>
        {
            answer.Property(a => a.Test).HasMaxLength(AuditGuidedAnswer.TestMaxLength);
            answer.Property(a => a.PageUrl).HasMaxLength(ScanUrl.MaxLength);
            answer.Property(a => a.Step).HasMaxLength(AuditGuidedAnswer.StepMaxLength);
            answer.Property(a => a.Item).HasMaxLength(AuditGuidedAnswer.ItemMaxLength);
            answer.Property(a => a.Answer).HasConversion<string>().HasMaxLength(16);
            answer.Property(a => a.Note).HasMaxLength(AuditGuidedAnswer.NoteMaxLength);
            // Addresses and selectors are too long for a unique index; one answer per item is kept by the endpoints.
            answer.HasIndex(a => new { a.AuditId, a.Test, a.Step });
            answer.HasOne<Audit>().WithMany().HasForeignKey(a => a.AuditId).OnDelete(DeleteBehavior.Cascade);
            answer.HasOne<EqlioUser>().WithMany().HasForeignKey(a => a.UpdatedBy).OnDelete(DeleteBehavior.SetNull);
        });

        modelBuilder.Entity<Ai.AltText.AltTextSuggestion>(suggestion =>
        {
            suggestion.Property(s => s.Selector).HasMaxLength(Ai.AltText.AltTextSuggestion.SelectorMaxLength);
            suggestion.Property(s => s.Kind).HasMaxLength(16);
            suggestion.Property(s => s.Source).HasMaxLength(Ai.AltText.AltTextSuggestion.SourceMaxLength);
            suggestion.Property(s => s.CurrentAlt).HasMaxLength(Ai.AltText.AltTextSuggestion.AltMaxLength);
            suggestion.Property(s => s.Reason).HasConversion<string>().HasMaxLength(16);
            suggestion.Property(s => s.Status).HasConversion<string>().HasMaxLength(16);
            suggestion.Property(s => s.Error).HasMaxLength(Ai.AltText.AltTextSuggestion.ErrorMaxLength);
            suggestion.Property(s => s.ImagePath).HasMaxLength(200);
            suggestion.Property(s => s.Context).HasColumnType("jsonb")
                .HasConversion(JsonColumn.Converter<Ai.AltText.AltTextContext>(), JsonColumn.Comparer<Ai.AltText.AltTextContext>());
            suggestion.Property(s => s.Language).HasMaxLength(16);
            suggestion.Property(s => s.NoteLanguage).HasMaxLength(16);
            suggestion.Property(s => s.Role).HasConversion<string>().HasMaxLength(16);
            suggestion.Property(s => s.SuggestedAlt).HasMaxLength(Ai.AltText.AltTextSuggestion.AltMaxLength);
            suggestion.Property(s => s.LongDescription).HasMaxLength(Ai.AltText.AltTextSuggestion.LongDescriptionMaxLength + 1);
            suggestion.Property(s => s.Note).HasMaxLength(Ai.AltText.AltTextSuggestion.NoteMaxLength + 1);
            suggestion.Property(s => s.Model).HasMaxLength(AiTaskModel.ModelMaxLength);
            suggestion.Property(s => s.Review).HasConversion<string>().HasMaxLength(16);
            suggestion.Property(s => s.ApprovedAlt).HasMaxLength(Ai.AltText.AltTextSuggestion.AltMaxLength);
            suggestion.HasIndex(s => new { s.ScanId, s.PageId, s.Selector }).IsUnique();
            suggestion.HasOne<Scan>().WithMany().HasForeignKey(s => s.ScanId).OnDelete(DeleteBehavior.Cascade);
            suggestion.HasOne<ScanPage>().WithMany().HasForeignKey(s => s.PageId).OnDelete(DeleteBehavior.Cascade);
            suggestion.HasOne<AiProvider>().WithMany().HasForeignKey(s => s.ProviderId).OnDelete(DeleteBehavior.SetNull);
            suggestion.HasOne<EqlioUser>().WithMany().HasForeignKey(s => s.ReviewedById).OnDelete(DeleteBehavior.SetNull);
            suggestion.HasOne<EqlioUser>().WithMany().HasForeignKey(s => s.RequestedById).OnDelete(DeleteBehavior.SetNull);
        });

        modelBuilder.Entity<Ai.Review.AiReviewRun>(run =>
        {
            run.Property(r => r.Kinds).HasColumnType("jsonb")
                .HasConversion(JsonColumn.Converter<List<Ai.Review.AiReviewKind>>(), JsonColumn.Comparer<List<Ai.Review.AiReviewKind>>());
            run.Property(r => r.Language).HasMaxLength(16);
            run.Property(r => r.Status).HasConversion<string>().HasMaxLength(16);
            run.HasIndex(r => new { r.ScanId, r.CreatedAt });
            run.HasOne<Scan>().WithMany().HasForeignKey(r => r.ScanId).OnDelete(DeleteBehavior.Cascade);
            run.HasOne<Audit>().WithMany().HasForeignKey(r => r.AuditId).OnDelete(DeleteBehavior.SetNull);
            run.HasOne<EqlioUser>().WithMany().HasForeignKey(r => r.RequestedById).OnDelete(DeleteBehavior.SetNull);
            run.HasMany(r => r.Pages).WithOne().HasForeignKey(p => p.RunId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Ai.Review.AiReviewPage>(page =>
        {
            page.Property(p => p.Kinds).HasColumnType("jsonb")
                .HasConversion(JsonColumn.Converter<List<Ai.Review.AiReviewKind>>(), JsonColumn.Comparer<List<Ai.Review.AiReviewKind>>());
            page.Property(p => p.Status).HasConversion<string>().HasMaxLength(16);
            page.Property(p => p.Error).HasMaxLength(Ai.Review.AiReviewPage.ErrorMaxLength);
            page.Property(p => p.Content).HasColumnType("jsonb")
                .HasConversion(JsonColumn.Converter<Ai.Review.AiReviewContent>(), JsonColumn.Comparer<Ai.Review.AiReviewContent>());
            page.Property(p => p.Outcomes).HasColumnType("jsonb")
                .HasConversion(JsonColumn.Converter<Dictionary<string, string>>(), JsonColumn.Comparer<Dictionary<string, string>>());
            page.HasIndex(p => new { p.RunId, p.PageId }).IsUnique();
            page.HasOne<ScanPage>().WithMany().HasForeignKey(p => p.PageId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Ai.Review.AiReviewFinding>(finding =>
        {
            finding.Property(f => f.Kind).HasConversion<string>().HasMaxLength(16);
            finding.Property(f => f.Selector).HasMaxLength(Ai.Review.AiReviewFinding.SelectorMaxLength);
            finding.Property(f => f.Excerpt).HasMaxLength(Ai.Review.AiReviewFinding.ExcerptMaxLength);
            finding.Property(f => f.Problem).HasMaxLength(Ai.Review.AiReviewFinding.ProblemMaxLength + 1);
            finding.Property(f => f.Suggestion).HasMaxLength(Ai.Review.AiReviewFinding.SuggestionMaxLength + 1);
            finding.Property(f => f.Confidence).HasConversion<string>().HasMaxLength(16);
            finding.Property(f => f.ImagePath).HasMaxLength(200);
            finding.Property(f => f.Status).HasConversion<string>().HasMaxLength(16);
            finding.Property(f => f.Model).HasMaxLength(AiTaskModel.ModelMaxLength);
            finding.HasIndex(f => new { f.ScanId, f.Status });
            finding.HasOne<Ai.Review.AiReviewRun>().WithMany().HasForeignKey(f => f.RunId).OnDelete(DeleteBehavior.Cascade);
            finding.HasOne<ScanPage>().WithMany().HasForeignKey(f => f.PageId).OnDelete(DeleteBehavior.Cascade);
            finding.HasOne<AiProvider>().WithMany().HasForeignKey(f => f.ProviderId).OnDelete(DeleteBehavior.SetNull);
            finding.HasOne<EqlioUser>().WithMany().HasForeignKey(f => f.ReviewedById).OnDelete(DeleteBehavior.SetNull);
        });

        modelBuilder.Entity<Ai.Summary.ScanSummary>(summary =>
        {
            summary.Property(s => s.Language).HasMaxLength(16);
            summary.Property(s => s.Text).HasMaxLength(Ai.Summary.ScanSummary.TextMaxLength);
            summary.Property(s => s.Model).HasMaxLength(AiTaskModel.ModelMaxLength);
            summary.Property(s => s.Facts).HasColumnType("jsonb");
            summary.HasIndex(s => new { s.ScanId, s.Language }).IsUnique();
            summary.HasOne<Scan>().WithMany().HasForeignKey(s => s.ScanId).OnDelete(DeleteBehavior.Cascade);
            summary.HasOne<AiProvider>().WithMany().HasForeignKey(s => s.ProviderId).OnDelete(DeleteBehavior.SetNull);
            summary.HasOne<EqlioUser>().WithMany().HasForeignKey(s => s.RequestedById).OnDelete(DeleteBehavior.SetNull);
        });

        modelBuilder.Entity<ScanPageInventory>(inventory =>
        {
            inventory.HasKey(i => i.PageId);
            inventory.Property(i => i.Data).HasColumnType("jsonb")
                .HasConversion(JsonColumn.Converter<PageInventory>(), JsonColumn.Comparer<PageInventory>());
            inventory.HasOne<ScanPage>().WithOne().HasForeignKey<ScanPageInventory>(i => i.PageId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<ScanPageKeyboard>(keyboard =>
        {
            keyboard.HasKey(k => k.PageId);
            keyboard.Property(k => k.Data).HasColumnType("jsonb")
                .HasConversion(JsonColumn.Converter<KeyboardWalk>(), JsonColumn.Comparer<KeyboardWalk>());
            keyboard.Property(k => k.ScreenshotPath).HasMaxLength(256);
            keyboard.HasOne<ScanPage>().WithOne(p => p.Keyboard).HasForeignKey<ScanPageKeyboard>(k => k.PageId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<AuditChecklistAnswer>(answer =>
        {
            answer.Property(a => a.Answer).HasConversion<string>().HasMaxLength(16);
            answer.Property(a => a.Note).HasMaxLength(AuditChecklistAnswer.NoteMaxLength);
            answer.Property(a => a.Evidence).HasMaxLength(AuditChecklistAnswer.EvidenceMaxLength);
            answer.HasIndex(a => new { a.AuditId, a.Question }).IsUnique();
            answer.HasOne<Audit>().WithMany().HasForeignKey(a => a.AuditId).OnDelete(DeleteBehavior.Cascade);
            answer.HasOne<EqlioUser>().WithMany().HasForeignKey(a => a.UpdatedBy).OnDelete(DeleteBehavior.SetNull);
        });

        modelBuilder.Entity<AuditCommissionMember>(member =>
        {
            member.Property(m => m.Name).HasMaxLength(AuditCommissionMember.NameMaxLength);
            member.Property(m => m.Title).HasMaxLength(AuditCommissionMember.TitleMaxLength);
            member.Property(m => m.Unit).HasMaxLength(AuditCommissionMember.UnitMaxLength);
            member.HasIndex(m => new { m.AuditId, m.Position });
            member.HasOne<Audit>().WithMany().HasForeignKey(m => m.AuditId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<AuditReviewTest>(test =>
        {
            test.Property(t => t.Stage).HasConversion<string>().HasMaxLength(16);
            test.Property(t => t.PerformedBy).HasMaxLength(AuditReviewTest.TextMaxLength);
            test.Property(t => t.DisabilityGroup).HasConversion<string>().HasMaxLength(32);
            test.Property(t => t.AssistiveTechnology).HasMaxLength(AuditReviewTest.TextMaxLength);
            test.Property(t => t.Tools).HasMaxLength(AuditReviewTest.TextMaxLength);
            test.Property(t => t.Result).HasMaxLength(AuditReviewTest.ResultMaxLength);
            test.HasIndex(t => new { t.AuditId, t.Date });
            test.HasOne<Audit>().WithMany().HasForeignKey(t => t.AuditId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<AuditTestSession>(session =>
        {
            session.Property(s => s.Tester).HasMaxLength(AuditTestSession.TesterMaxLength);
            session.Property(s => s.DisabilityCategory).HasConversion<string>().HasMaxLength(16);
            session.Property(s => s.AssistiveTechnology).HasConversion<string>().HasMaxLength(16);
            session.Property(s => s.AssistiveTechnologyName).HasMaxLength(AuditTestSession.TextMaxLength);
            session.Property(s => s.AssistiveTechnologyVersion).HasMaxLength(AuditTestSession.TextMaxLength);
            session.Property(s => s.Browser).HasMaxLength(AuditTestSession.TextMaxLength);
            session.Property(s => s.OperatingSystem).HasMaxLength(AuditTestSession.TextMaxLength);
            session.Property(s => s.Device).HasMaxLength(AuditTestSession.TextMaxLength);
            session.Property(s => s.Observations).HasMaxLength(AuditTestSession.ObservationsMaxLength);
            // The category is health data: the database itself refuses it without consent.
            session.ToTable(t => t.HasCheckConstraint("CK_AuditTestSessions_Consent", "\"DisabilityCategory\" IS NULL OR \"Consent\""));
            session.HasIndex(s => new { s.AuditId, s.Date });
            session.HasOne<Audit>().WithMany().HasForeignKey(s => s.AuditId).OnDelete(DeleteBehavior.Cascade);
            session.HasOne<EqlioUser>().WithMany().HasForeignKey(s => s.CreatedBy).OnDelete(DeleteBehavior.SetNull);
            session.HasMany(s => s.Tasks).WithOne().HasForeignKey(t => t.SessionId).OnDelete(DeleteBehavior.Cascade);
            session.HasMany(s => s.Files).WithOne().HasForeignKey(f => f.SessionId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<AuditTestTask>(task =>
        {
            task.Property(t => t.Title).HasMaxLength(AuditTestTask.TitleMaxLength);
            task.Property(t => t.Outcome).HasConversion<string>().HasMaxLength(16);
            task.Property(t => t.Observation).HasMaxLength(AuditTestTask.ObservationMaxLength);
            task.HasIndex(t => new { t.SessionId, t.Position });
        });

        modelBuilder.Entity<AuditTestFile>(file =>
        {
            file.Property(f => f.Name).HasMaxLength(EvidenceFile.NameMaxLength);
            file.Property(f => f.FilePath).HasMaxLength(256);
            file.Property(f => f.ContentType).HasMaxLength(64);
            file.HasIndex(f => f.SessionId);
        });

        modelBuilder.Entity<SignLanguage.SignLanguageVideo>(video =>
        {
            video.Property(v => v.Title).HasMaxLength(SignLanguage.SignLanguageVideo.TitleMaxLength);
            video.Property(v => v.Language).HasMaxLength(8);
            video.Property(v => v.Interpreter).HasMaxLength(SignLanguage.SignLanguageVideo.InterpreterMaxLength);
            video.Property(v => v.Transcript).HasMaxLength(SignLanguage.SignLanguageVideo.TranscriptMaxLength);
            video.Property(v => v.FileName).HasMaxLength(EvidenceFile.NameMaxLength);
            video.Property(v => v.FilePath).HasMaxLength(256);
            video.Property(v => v.ContentType).HasMaxLength(32);
            video.Property(v => v.RenditionStatus).HasConversion<string>().HasMaxLength(16);
            video.Property(v => v.Renditions).HasColumnType("jsonb")
                .HasConversion(JsonColumn.Converter<List<SignLanguage.SignLanguageRendition>>(), JsonColumn.Comparer<List<SignLanguage.SignLanguageRendition>>());
            video.HasIndex(v => new { v.ProjectId, v.CreatedAt });
            video.HasOne<Project>().WithMany().HasForeignKey(v => v.ProjectId).OnDelete(DeleteBehavior.Cascade);
            video.HasMany(v => v.Bindings).WithOne().HasForeignKey(b => b.VideoId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<SignLanguage.SignLanguageBinding>(binding =>
        {
            binding.Property(b => b.Kind).HasConversion<string>().HasMaxLength(16);
            binding.Property(b => b.Url).HasMaxLength(SignLanguage.SignLanguageBinding.UrlMaxLength);
            binding.Property(b => b.Selector).HasMaxLength(SignLanguage.SignLanguageBinding.SectionMaxLength);
            binding.Property(b => b.Heading).HasMaxLength(SignLanguage.SignLanguageBinding.SectionMaxLength);
            binding.HasIndex(b => b.VideoId);
        });

        modelBuilder.Entity<Documents.AudioVersions.AudioVersion>(version =>
        {
            version.Property(v => v.Title).HasMaxLength(Documents.AudioVersions.AudioVersion.TitleMaxLength);
            version.Property(v => v.Language).HasMaxLength(35);
            version.Property(v => v.Source).HasConversion<string>().HasMaxLength(16);
            version.Property(v => v.FileName).HasMaxLength(Documents.AudioVersions.AudioVersion.FileNameMaxLength);
            version.Property(v => v.Sections).HasColumnType("jsonb")
                .HasConversion(JsonColumn.Converter<List<Documents.AudioVersions.AudioSection>>(), JsonColumn.Comparer<List<Documents.AudioVersions.AudioSection>>());
            version.Property(v => v.AudioStatus).HasConversion<string>().HasMaxLength(16);
            version.Property(v => v.AudioVoice).HasMaxLength(200);
            version.Property(v => v.AudioContentType).HasMaxLength(32);
            version.Property(v => v.AudioError).HasMaxLength(1000);
            version.Property(v => v.CreatedByEmail).HasMaxLength(ReportShare.EmailMaxLength);
            version.HasIndex(v => new { v.ProjectId, v.CreatedAt });
            version.HasOne<Project>().WithMany().HasForeignKey(v => v.ProjectId).OnDelete(DeleteBehavior.Cascade);
            version.HasOne<EqlioUser>().WithMany().HasForeignKey(v => v.CreatedById).OnDelete(DeleteBehavior.SetNull);
        });

        modelBuilder.Entity<Documents.ContentPages.ContentPage>(page =>
        {
            page.Property(p => p.Slug).HasMaxLength(Documents.ContentPages.ContentPage.LongSlugLength);
            page.Property(p => p.Title).HasMaxLength(Documents.ContentPages.ContentPage.TitleMaxLength);
            page.Property(p => p.Language).HasMaxLength(35);
            page.Property(p => p.EasyReadText).HasMaxLength(Documents.ContentPages.ContentPage.EasyReadMaxLength);
            page.Property(p => p.FullText).HasMaxLength(Documents.ContentPages.ContentPage.FullTextMaxLength);
            page.Property(p => p.CreatedByEmail).HasMaxLength(ReportShare.EmailMaxLength);
            page.HasIndex(p => p.Slug).IsUnique();
            page.HasIndex(p => new { p.ProjectId, p.CreatedAt });
            page.HasOne<Project>().WithMany().HasForeignKey(p => p.ProjectId).OnDelete(DeleteBehavior.Cascade);
            page.HasOne<Documents.AudioVersions.AudioVersion>().WithMany().HasForeignKey(p => p.AudioVersionId).OnDelete(DeleteBehavior.SetNull);
            page.HasOne<SignLanguage.SignLanguageVideo>().WithMany().HasForeignKey(p => p.SignLanguageVideoId).OnDelete(DeleteBehavior.SetNull);
            page.HasOne<EqlioUser>().WithMany().HasForeignKey(p => p.CreatedById).OnDelete(DeleteBehavior.SetNull);
        });

        modelBuilder.Entity<AuditReport>(report =>
        {
            report.Property(r => r.Kind).HasConversion<string>().HasMaxLength(16).HasDefaultValue(AuditReportKind.Results).HasSentinel((AuditReportKind)(-1));
            report.Property(r => r.Language).HasMaxLength(16);
            report.Property(r => r.Status).HasConversion<string>().HasMaxLength(16);
            report.Property(r => r.InstallationUrl).HasMaxLength(ScanReport.InstallationUrlMaxLength);
            report.Property(r => r.HtmlPath).HasMaxLength(256);
            report.Property(r => r.PdfPath).HasMaxLength(256);
            report.Property(r => r.Error).HasMaxLength(ScanReport.ErrorMaxLength);
            report.HasIndex(r => new { r.AuditId, r.CreatedAt });
            report.HasOne<Audit>().WithMany().HasForeignKey(r => r.AuditId).OnDelete(DeleteBehavior.Cascade);
            report.HasOne<AccessibilityStatement>().WithMany().HasForeignKey(r => r.StatementId).OnDelete(DeleteBehavior.Cascade);
            report.HasOne<ConformanceReport>().WithMany().HasForeignKey(r => r.ConformanceReportId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<ConformanceReport>(report =>
        {
            report.Property(r => r.Edition).HasConversion<string>().HasMaxLength(16);
            report.Property(r => r.Language).HasMaxLength(16);
            report.Property(r => r.Content).HasColumnType("jsonb")
                .HasConversion(JsonColumn.Converter<ConformanceContent>(), JsonColumn.Comparer<ConformanceContent>());
            report.HasIndex(r => new { r.AuditId, r.CreatedAt });
            report.HasOne<Audit>().WithMany().HasForeignKey(r => r.AuditId).OnDelete(DeleteBehavior.Cascade);
            report.HasOne<EqlioUser>().WithMany().HasForeignKey(r => r.UpdatedBy).OnDelete(DeleteBehavior.SetNull);
        });

        modelBuilder.Entity<AccessibilityStatement>(statement =>
        {
            statement.Property(s => s.Template).HasConversion<string>().HasMaxLength(16);
            statement.Property(s => s.Language).HasMaxLength(16);
            statement.Property(s => s.Content).HasColumnType("jsonb")
                .HasConversion(JsonColumn.Converter<StatementContent>(), JsonColumn.Comparer<StatementContent>());
            statement.HasIndex(s => new { s.AuditId, s.CreatedAt });
            statement.HasOne<Audit>().WithMany().HasForeignKey(s => s.AuditId).OnDelete(DeleteBehavior.Cascade);
            statement.HasOne<EqlioUser>().WithMany().HasForeignKey(s => s.FullConfirmedBy).OnDelete(DeleteBehavior.SetNull);
            statement.HasOne<EqlioUser>().WithMany().HasForeignKey(s => s.UpdatedBy).OnDelete(DeleteBehavior.SetNull);
        });

        modelBuilder.Entity<ScanReport>(report =>
        {
            report.Property(r => r.Language).HasMaxLength(16);
            report.Property(r => r.Status).HasConversion<string>().HasMaxLength(16);
            report.Property(r => r.Detail).HasConversion<string>().HasMaxLength(16);
            report.Property(r => r.InstallationUrl).HasMaxLength(ScanReport.InstallationUrlMaxLength);
            report.Property(r => r.HtmlPath).HasMaxLength(256);
            report.Property(r => r.PdfPath).HasMaxLength(256);
            report.Property(r => r.Error).HasMaxLength(ScanReport.ErrorMaxLength);
            report.HasIndex(r => new { r.ScanId, r.CreatedAt });
            report.HasOne<Scan>().WithMany().HasForeignKey(r => r.ScanId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<ReportShare>(share =>
        {
            share.Property(s => s.Hash).HasMaxLength(64);
            share.Property(s => s.PasswordHash).HasMaxLength(256);
            share.Property(s => s.CreatedByEmail).HasMaxLength(ReportShare.EmailMaxLength);
            share.HasIndex(s => s.Hash).IsUnique();
            share.HasIndex(s => new { s.ProjectId, s.CreatedAt });
            share.ToTable(table => table.HasCheckConstraint(
                "CK_ReportShares_OneReport", "num_nonnulls(\"ScanReportId\", \"AuditReportId\", \"AudioVersionId\") = 1"));
            share.HasOne<Project>().WithMany().HasForeignKey(s => s.ProjectId).OnDelete(DeleteBehavior.Cascade);
            share.HasOne<ScanReport>().WithMany().HasForeignKey(s => s.ScanReportId).OnDelete(DeleteBehavior.Cascade);
            share.HasOne<AuditReport>().WithMany().HasForeignKey(s => s.AuditReportId).OnDelete(DeleteBehavior.Cascade);
            share.HasOne<Documents.AudioVersions.AudioVersion>().WithMany().HasForeignKey(s => s.AudioVersionId).OnDelete(DeleteBehavior.Cascade);
            share.HasOne<EqlioUser>().WithMany().HasForeignKey(s => s.CreatedById).OnDelete(DeleteBehavior.SetNull);
        });
    }
}

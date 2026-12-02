using Eqlio.Core.Accounts;
using Eqlio.Core.Projects;
using Eqlio.Core.Scans;
using Microsoft.AspNetCore.DataProtection.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace Eqlio.Core.Data;

public class EqlioDbContext(DbContextOptions<EqlioDbContext> options)
    : IdentityDbContext<EqlioUser, EqlioRole, Guid>(options), IDataProtectionKeyContext
{
    public DbSet<DataProtectionKey> DataProtectionKeys => Set<DataProtectionKey>();

    public DbSet<Project> Projects => Set<Project>();

    public DbSet<Scan> Scans => Set<Scan>();

    public DbSet<ScanIssue> ScanIssues => Set<ScanIssue>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Project>(project =>
        {
            project.Property(p => p.Name).HasMaxLength(Project.NameMaxLength);
            project.Property(p => p.BaseUrl).HasMaxLength(ScanUrl.MaxLength);
            project.Property(p => p.DefaultLanguage).HasMaxLength(16);
            project.OwnsOne(p => p.Settings, settings => settings.ToJson());
            project.HasIndex(p => p.Name);
            project.HasMany(p => p.Scans).WithOne(s => s.Project).HasForeignKey(s => s.ProjectId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Scan>(scan =>
        {
            scan.Property(s => s.Url).HasMaxLength(ScanUrl.MaxLength);
            scan.Property(s => s.Status).HasConversion<string>().HasMaxLength(16);
            scan.Property(s => s.EngineVersion).HasMaxLength(64);
            scan.HasIndex(s => s.CreatedAt);
            scan.HasIndex(s => new { s.ProjectId, s.CreatedAt });
            scan.HasMany(s => s.Issues).WithOne().HasForeignKey(i => i.ScanId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<ScanIssue>(issue =>
        {
            issue.Property(i => i.RuleId).HasMaxLength(128);
            issue.Property(i => i.Impact).HasMaxLength(16);
            issue.HasIndex(i => new { i.ScanId, i.RuleId });
        });
    }
}

using Microsoft.EntityFrameworkCore;
using QPilot.Domain.Entities;
using DomainApplication = QPilot.Domain.Entities.Application;

namespace QPilot.Infrastructure.Persistence;

public sealed class QPilotDbContext(DbContextOptions<QPilotDbContext> options) : DbContext(options)
{
    public const string DefaultSchema = "pilot";

    public DbSet<Cluster> Clusters => Set<Cluster>();
    public DbSet<DomainApplication> Applications => Set<DomainApplication>();
    public DbSet<Deployment> Deployments => Set<Deployment>();
    public DbSet<AuditEvent> AuditEvents => Set<AuditEvent>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema(DefaultSchema);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(QPilotDbContext).Assembly);
    }
}

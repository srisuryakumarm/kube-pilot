using Microsoft.EntityFrameworkCore;
using KubePilot.Domain.Entities;
using DomainApplication = KubePilot.Domain.Entities.Application;

namespace KubePilot.Infrastructure.Persistence;

public sealed class KubePilotDbContext(DbContextOptions<KubePilotDbContext> options) : DbContext(options)
{
    public const string DefaultSchema = "pilot";

    public DbSet<Cluster> Clusters => Set<Cluster>();
    public DbSet<DomainApplication> Applications => Set<DomainApplication>();
    public DbSet<Deployment> Deployments => Set<Deployment>();
    public DbSet<AuditEvent> AuditEvents => Set<AuditEvent>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema(DefaultSchema);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(KubePilotDbContext).Assembly);
    }
}

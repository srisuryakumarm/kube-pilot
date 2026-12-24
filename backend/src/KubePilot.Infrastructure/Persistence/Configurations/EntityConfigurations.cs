using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using KubePilot.Domain.Entities;
using DomainApplication = KubePilot.Domain.Entities.Application;

namespace KubePilot.Infrastructure.Persistence.Configurations;

internal sealed class ClusterConfiguration : IEntityTypeConfiguration<Cluster>
{
    public void Configure(EntityTypeBuilder<Cluster> builder)
    {
        builder.ToTable("clusters", KubePilotDbContext.DefaultSchema);
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id).HasColumnName("id");
        builder.Property(x => x.Name).HasColumnName("name").HasMaxLength(150).IsRequired();
        builder.Property(x => x.ContextName).HasColumnName("context_name").HasMaxLength(200).IsRequired();
        builder.Property(x => x.ApiServerEndpoint).HasColumnName("api_server_endpoint").HasMaxLength(500);
        builder.Property(x => x.KubernetesVersion).HasColumnName("kubernetes_version").HasMaxLength(50);
        builder.Property(x => x.DefaultNamespace).HasColumnName("default_namespace").HasMaxLength(63).IsRequired();
        builder.Property(x => x.Status).HasColumnName("status").HasMaxLength(32).HasConversion<string>().IsRequired();
        builder.Property(x => x.LastHealthCheckAt).HasColumnName("last_health_check_at");
        builder.Property(x => x.CreatedAt).HasColumnName("created_at").IsRequired();
        builder.Property(x => x.UpdatedAt).HasColumnName("updated_at").IsRequired();

        builder.HasIndex(x => x.Name).IsUnique().HasDatabaseName("uq_clusters_name");
        builder.HasIndex(x => x.ContextName).IsUnique().HasDatabaseName("uq_clusters_context_name");
        builder.HasIndex(x => x.Status).HasDatabaseName("ix_clusters_status");
    }
}

internal sealed class ApplicationConfiguration : IEntityTypeConfiguration<DomainApplication>
{
    public void Configure(EntityTypeBuilder<DomainApplication> builder)
    {
        builder.ToTable("applications", KubePilotDbContext.DefaultSchema);
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id).HasColumnName("id");
        builder.Property(x => x.Name).HasColumnName("name").HasMaxLength(150).IsRequired();
        builder.Property(x => x.Description).HasColumnName("description").HasMaxLength(1000);
        builder.Property(x => x.RepositoryUrl).HasColumnName("repository_url").HasMaxLength(500);
        builder.Property(x => x.ContainerImage).HasColumnName("container_image").HasMaxLength(500).IsRequired();
        builder.Property(x => x.DefaultImageTag).HasColumnName("default_image_tag").HasMaxLength(128).IsRequired();
        builder.Property(x => x.ContainerPort).HasColumnName("container_port").IsRequired();
        builder.Property(x => x.ClusterId).HasColumnName("cluster_id").IsRequired();
        builder.Property(x => x.Namespace).HasColumnName("namespace").HasMaxLength(63).IsRequired();
        builder.Property(x => x.Status).HasColumnName("status").HasMaxLength(32).HasConversion<string>().IsRequired();
        builder.Property(x => x.CreatedAt).HasColumnName("created_at").IsRequired();
        builder.Property(x => x.UpdatedAt).HasColumnName("updated_at").IsRequired();

        builder.HasOne(x => x.Cluster)
            .WithMany(c => c.Applications)
            .HasForeignKey(x => x.ClusterId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(x => new { x.ClusterId, x.Namespace, x.Name })
            .IsUnique()
            .HasDatabaseName("uq_applications_cluster_namespace_name");
    }
}

internal sealed class DeploymentConfiguration : IEntityTypeConfiguration<Deployment>
{
    public void Configure(EntityTypeBuilder<Deployment> builder)
    {
        builder.ToTable("deployments", KubePilotDbContext.DefaultSchema);
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id).HasColumnName("id");
        builder.Property(x => x.ApplicationId).HasColumnName("application_id").IsRequired();
        builder.Property(x => x.ClusterId).HasColumnName("cluster_id").IsRequired();
        builder.Property(x => x.Version).HasColumnName("version").HasMaxLength(128).IsRequired();
        builder.Property(x => x.Image).HasColumnName("image").HasMaxLength(650).IsRequired();
        builder.Property(x => x.Namespace).HasColumnName("namespace").HasMaxLength(63).IsRequired();
        builder.Property(x => x.KubernetesDeploymentName).HasColumnName("kubernetes_deployment_name").HasMaxLength(63).IsRequired();
        builder.Property(x => x.Status).HasColumnName("status").HasMaxLength(32).HasConversion<string>().IsRequired();
        builder.Property(x => x.Replicas).HasColumnName("replicas").IsRequired();
        builder.Property(x => x.ReadyReplicas).HasColumnName("ready_replicas").IsRequired();
        builder.Property(x => x.ContainerPort).HasColumnName("container_port").IsRequired();
        builder.Property(x => x.ServiceName).HasColumnName("service_name").HasMaxLength(63);
        builder.Property(x => x.ServicePort).HasColumnName("service_port");
        builder.Property(x => x.DeploymentTimeoutSeconds).HasColumnName("deployment_timeout_seconds").IsRequired();
        builder.Property(x => x.ErrorMessage).HasColumnName("error_message").HasMaxLength(2000);
        builder.Property(x => x.RequestedAt).HasColumnName("requested_at").IsRequired();
        builder.Property(x => x.CompletedAt).HasColumnName("completed_at");
        builder.Property(x => x.CreatedAt).HasColumnName("created_at").IsRequired();

        builder.HasOne(x => x.Application)
            .WithMany(a => a.Deployments)
            .HasForeignKey(x => x.ApplicationId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.Cluster)
            .WithMany(c => c.Deployments)
            .HasForeignKey(x => x.ClusterId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class AuditEventConfiguration : IEntityTypeConfiguration<AuditEvent>
{
    public void Configure(EntityTypeBuilder<AuditEvent> builder)
    {
        builder.ToTable("audit_events", KubePilotDbContext.DefaultSchema);
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id).HasColumnName("id");
        builder.Property(x => x.EventType).HasColumnName("event_type").HasMaxLength(100).IsRequired();
        builder.Property(x => x.EntityType).HasColumnName("entity_type").HasMaxLength(100).IsRequired();
        builder.Property(x => x.EntityId).HasColumnName("entity_id");
        builder.Property(x => x.Description).HasColumnName("description").HasMaxLength(2000).IsRequired();
        builder.Property(x => x.CreatedAt).HasColumnName("created_at").IsRequired();
    }
}

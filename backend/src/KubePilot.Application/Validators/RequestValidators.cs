using FluentValidation;
using KubePilot.Application.DTOs;
using KubePilot.Domain.Rules;

namespace KubePilot.Application.Validators;

public sealed class CreateClusterRequestValidator : AbstractValidator<CreateClusterRequest>
{
    public CreateClusterRequestValidator()
    {
        RuleFor(x => x.Name)
            .NotEmpty().WithMessage("Cluster name is required.")
            .MaximumLength(150).WithMessage("Cluster name must not exceed 150 characters.");

        RuleFor(x => x.ContextName)
            .NotEmpty().WithMessage("Kubernetes context name is required.")
            .MaximumLength(200).WithMessage("Context name must not exceed 200 characters.");

        RuleFor(x => x.DefaultNamespace)
            .Must(ns => string.IsNullOrWhiteSpace(ns) || KubernetesNaming.IsValidDnsLabel(ns.Trim()))
            .WithMessage("Default namespace must be a valid DNS-1123 label (lowercase letters, digits, hyphens; max 63 chars).")
            .Must(ns => string.IsNullOrWhiteSpace(ns) || !KubernetesNaming.IsReservedNamespace(ns))
            .WithMessage("Reserved Kubernetes namespaces (default, kube-system, kube-public, kube-node-lease) are not allowed.");
    }
}

public sealed class UpdateClusterRequestValidator : AbstractValidator<UpdateClusterRequest>
{
    public UpdateClusterRequestValidator()
    {
        RuleFor(x => x.Name)
            .NotEmpty().WithMessage("Cluster name is required.")
            .MaximumLength(150).WithMessage("Cluster name must not exceed 150 characters.");

        RuleFor(x => x.ContextName)
            .NotEmpty().WithMessage("Kubernetes context name is required.")
            .MaximumLength(200).WithMessage("Context name must not exceed 200 characters.");

        RuleFor(x => x.DefaultNamespace)
            .Must(ns => string.IsNullOrWhiteSpace(ns) || KubernetesNaming.IsValidDnsLabel(ns.Trim()))
            .WithMessage("Default namespace must be a valid DNS-1123 label (lowercase letters, digits, hyphens; max 63 chars).")
            .Must(ns => string.IsNullOrWhiteSpace(ns) || !KubernetesNaming.IsReservedNamespace(ns))
            .WithMessage("Reserved Kubernetes namespaces (default, kube-system, kube-public, kube-node-lease) are not allowed.");
    }
}

public sealed class CreateApplicationRequestValidator : AbstractValidator<CreateApplicationRequest>
{
    public CreateApplicationRequestValidator()
    {
        RuleFor(x => x.Name)
            .NotEmpty().WithMessage("Application name is required.")
            .MaximumLength(150).WithMessage("Application name must not exceed 150 characters.")
            .Must(n => KubernetesNaming.IsValidDnsLabel(KubernetesNaming.ToDnsLabel(n, string.Empty)))
            .WithMessage("Application name must contain at least one alphanumeric character.");

        RuleFor(x => x.Description)
            .MaximumLength(1000).WithMessage("Description must not exceed 1000 characters.");

        RuleFor(x => x.RepositoryUrl)
            .MaximumLength(500).WithMessage("Repository URL must not exceed 500 characters.")
            .Must(url => string.IsNullOrWhiteSpace(url) || (Uri.TryCreate(url.Trim(), UriKind.Absolute, out var parsed) && (parsed.Scheme == Uri.UriSchemeHttp || parsed.Scheme == Uri.UriSchemeHttps)))
            .WithMessage("Repository URL must be a valid http or https URL.");

        RuleFor(x => x.ContainerImage)
            .NotEmpty().WithMessage("Container image repository is required.")
            .MaximumLength(500).WithMessage("Container image must not exceed 500 characters.")
            .Must(img => !img.Trim().Contains(' ', StringComparison.Ordinal))
            .WithMessage("Container image must not contain whitespace.");

        RuleFor(x => x.DefaultImageTag)
            .NotEmpty().WithMessage("Default image tag is required.")
            .MaximumLength(128).WithMessage("Default image tag must not exceed 128 characters.")
            .Must(tag => !tag.Trim().Contains(' ', StringComparison.Ordinal))
            .WithMessage("Default image tag must not contain whitespace.");

        RuleFor(x => x.ContainerPort)
            .InclusiveBetween(1, 65535).WithMessage("Container port must be between 1 and 65535.");

        RuleFor(x => x.ClusterId)
            .NotEmpty().WithMessage("Target cluster is required.");

        RuleFor(x => x.Namespace)
            .Must(ns => string.IsNullOrWhiteSpace(ns) || KubernetesNaming.IsValidDnsLabel(ns.Trim()))
            .WithMessage("Namespace must be a valid DNS-1123 label.")
            .Must(ns => string.IsNullOrWhiteSpace(ns) || !KubernetesNaming.IsReservedNamespace(ns))
            .WithMessage("Reserved Kubernetes namespaces are not allowed.");
    }
}

public sealed class UpdateApplicationRequestValidator : AbstractValidator<UpdateApplicationRequest>
{
    public UpdateApplicationRequestValidator()
    {
        RuleFor(x => x.Name)
            .NotEmpty().WithMessage("Application name is required.")
            .MaximumLength(150).WithMessage("Application name must not exceed 150 characters.");

        RuleFor(x => x.Description)
            .MaximumLength(1000).WithMessage("Description must not exceed 1000 characters.");

        RuleFor(x => x.RepositoryUrl)
            .MaximumLength(500).WithMessage("Repository URL must not exceed 500 characters.")
            .Must(url => string.IsNullOrWhiteSpace(url) || (Uri.TryCreate(url.Trim(), UriKind.Absolute, out var parsed) && (parsed.Scheme == Uri.UriSchemeHttp || parsed.Scheme == Uri.UriSchemeHttps)))
            .WithMessage("Repository URL must be a valid http or https URL.");

        RuleFor(x => x.ContainerImage)
            .NotEmpty().WithMessage("Container image repository is required.")
            .MaximumLength(500).WithMessage("Container image must not exceed 500 characters.")
            .Must(img => !img.Trim().Contains(' ', StringComparison.Ordinal))
            .WithMessage("Container image must not contain whitespace.");

        RuleFor(x => x.DefaultImageTag)
            .NotEmpty().WithMessage("Default image tag is required.")
            .MaximumLength(128).WithMessage("Default image tag must not exceed 128 characters.")
            .Must(tag => !tag.Trim().Contains(' ', StringComparison.Ordinal))
            .WithMessage("Default image tag must not contain whitespace.");

        RuleFor(x => x.ContainerPort)
            .InclusiveBetween(1, 65535).WithMessage("Container port must be between 1 and 65535.");

        RuleFor(x => x.ClusterId)
            .NotEmpty().WithMessage("Target cluster is required.");

        RuleFor(x => x.Namespace)
            .Must(ns => string.IsNullOrWhiteSpace(ns) || KubernetesNaming.IsValidDnsLabel(ns.Trim()))
            .WithMessage("Namespace must be a valid DNS-1123 label.")
            .Must(ns => string.IsNullOrWhiteSpace(ns) || !KubernetesNaming.IsReservedNamespace(ns))
            .WithMessage("Reserved Kubernetes namespaces are not allowed.");
    }
}

public sealed class CreateDeploymentRequestValidator : AbstractValidator<CreateDeploymentRequest>
{
    public CreateDeploymentRequestValidator()
    {
        RuleFor(x => x.ApplicationId)
            .NotEmpty().WithMessage("Application is required.");

        RuleFor(x => x.ClusterId)
            .NotEmpty().WithMessage("Cluster is required.");

        RuleFor(x => x.ImageRepository)
            .MaximumLength(500).WithMessage("Image repository must not exceed 500 characters.")
            .Must(img => string.IsNullOrWhiteSpace(img) || !img.Trim().Contains(' ', StringComparison.Ordinal))
            .WithMessage("Image repository must not contain whitespace.");

        RuleFor(x => x.Version)
            .NotEmpty().WithMessage("Image tag / version is required.")
            .MaximumLength(128).WithMessage("Version must not exceed 128 characters.")
            .Must(v => !v.Trim().Contains(' ', StringComparison.Ordinal))
            .WithMessage("Version must not contain whitespace.");

        RuleFor(x => x.Replicas)
            .InclusiveBetween(1, 10)
            .When(x => x.Replicas.HasValue)
            .WithMessage("Replicas must be between 1 and 10 in development phase.");

        RuleFor(x => x.TimeoutSeconds)
            .InclusiveBetween(10, 600)
            .When(x => x.TimeoutSeconds.HasValue)
            .WithMessage("Timeout must be between 10 and 600 seconds.");
    }
}

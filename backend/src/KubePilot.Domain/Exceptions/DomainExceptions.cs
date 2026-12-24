namespace KubePilot.Domain.Exceptions;

public abstract class DomainException(string message) : Exception(message);

public sealed class NotFoundException(string message) : DomainException(message);

public sealed class ConflictException(string message) : DomainException(message);

public sealed class ForbiddenNamespaceException(string message) : DomainException(message);

public sealed class KubernetesOperationException(string message, Exception? innerException = null)
    : Exception(message, innerException);

namespace DistributedCarAuction.Domain.Exceptions;

/// <summary>
/// Base class for all domain-specific exceptions.
/// Provides a consistent way to categorize and handle domain errors.
/// </summary>
public abstract class DomainException : Exception
{
    /// <summary>
    /// A machine-readable error code for categorizing the exception.
    /// </summary>
    public string ErrorCode { get; }

    /// <summary>
    /// The HTTP status code that should be returned for this exception.
    /// Allows the exception to carry its own mapping, simplifying middleware logic.
    /// Default: 400 (Bad Request)
    /// </summary>
    public virtual int HttpStatusCode => 400;

    protected DomainException(string errorCode, string message) : base(message)
    {
        ErrorCode = errorCode;
    }

    protected DomainException(string errorCode, string message, Exception innerException) 
        : base(message, innerException)
    {
        ErrorCode = errorCode;
    }
}
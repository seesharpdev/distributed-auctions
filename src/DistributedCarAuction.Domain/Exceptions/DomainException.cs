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
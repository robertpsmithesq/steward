namespace Steward.Application.Common.Exceptions;

public sealed class ConcurrencyException(
    string message,
    Exception innerException)
    : Exception(message, innerException);

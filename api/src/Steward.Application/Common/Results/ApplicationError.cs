namespace Steward.Application.Common.Results;

public sealed record ApplicationError(
    string Code,
    string Message,
    ErrorType Type);

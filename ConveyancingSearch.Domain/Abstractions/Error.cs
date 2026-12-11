namespace ConveyancingSearch.Domain.Abstractions;

public enum ErrorType
{
    Failure,
    Validation,
    Unavailable
}

public sealed record Error(string Code, string Description, ErrorType Type)
{
    public static readonly Error None = new(string.Empty, string.Empty, ErrorType.Failure);

    public static Error Validation(string code, string description) => new(code, description, ErrorType.Validation);
    public static Error Unavailable(string code, string description) => new(code, description, ErrorType.Unavailable);
}

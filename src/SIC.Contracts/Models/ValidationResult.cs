namespace SIC.Contracts.Models;

public sealed record ValidationResult(bool IsValid, IReadOnlyList<string> Errors)
{
    public static ValidationResult Success { get; } = new(true, Array.Empty<string>());

    public static ValidationResult Failure(params string[] errors)
    {
        return new ValidationResult(false, errors);
    }
}

namespace SIC.Functional.Contracts.Results;

public sealed record FunctionalCompilationError(string Code, int NodeIndex, string Message);

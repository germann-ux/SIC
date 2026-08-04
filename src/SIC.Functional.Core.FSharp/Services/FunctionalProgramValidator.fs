namespace SIC.Functional.Core

open System
open System.Collections.Generic
open SIC.Functional.Contracts.Expressions
open SIC.Functional.Contracts.Results

[<AbstractClass; Sealed>]
type FunctionalProgramValidator private () =
    static member Validate(expression: FunctionalExpression) : IReadOnlyList<FunctionalCompilationError> =
        ArgumentNullException.ThrowIfNull expression
        FunctionalExpressionCompiler.Compile(expression).Errors

[<AbstractClass; Sealed>]
type FunctionalRenderWorkCounter private () =
    static member Estimate(expression: CompiledFunctionalExpression, evaluatedSamples: int) =
        ArgumentNullException.ThrowIfNull expression
        if evaluatedSamples < 0 then invalidArg "evaluatedSamples" "Sample count cannot be negative."
        let samples = uint64 evaluatedSamples
        if samples > UInt64.MaxValue / uint64 expression.NodeCount then raise (OverflowException("Static work overflowed."))
        let units = uint64 expression.NodeCount * samples
        if units > expression.MaximumRenderWork then raise (InvalidOperationException("Static work exceeds the compiled limit."))
        units

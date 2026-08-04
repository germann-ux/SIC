namespace SIC.Functional.Core

open System
open System.Collections.Generic
open SIC.Functional.Contracts.Expressions
open SIC.Functional.Contracts.Results

[<Sealed>]
type FunctionalCompilationResult internal (expression: CompiledFunctionalExpression, errors: FunctionalCompilationError array) =
    member _.Success = errors.Length = 0
    member _.Expression = expression
    member _.Errors : IReadOnlyList<FunctionalCompilationError> = errors

[<AbstractClass; Sealed>]
type FunctionalExpressionCompiler private () =
    static member Compile(expression: FunctionalExpression) =
        ArgumentNullException.ThrowIfNull expression
        let errors = ResizeArray<FunctionalCompilationError>()
        let depths = Array.zeroCreate expression.Nodes.Length
        let semantic = Array.zeroCreate expression.Nodes.Length
        let edgeCount = expression.Nodes |> Seq.sumBy (fun node -> node.Inputs.Length)
        let compileUnits = uint64 expression.Nodes.Length + uint64 edgeCount + uint64 expression.Parameters.Length
        let compileWork = FunctionalCompileWork(compileUnits, expression.Nodes.Length, edgeCount, expression.Parameters.Length)
        if compileUnits > expression.Limits.MaximumCompileWork then
            errors.Add(FunctionalCompilationError("StaticBudget", -1, "Static compilation work exceeds the configured limit."))
        if expression.Nodes.Length > expression.Limits.MaximumNodes then
            errors.Add(FunctionalCompilationError("NodeLimit", -1, "Node count exceeds the configured limit."))
        if expression.Parameters.Length > expression.Limits.MaximumParameters then
            errors.Add(FunctionalCompilationError("ParameterLimit", -1, "Parameter count exceeds the configured limit."))
        for parameterIndex = 0 to expression.Parameters.Length - 1 do
            if not (Single.IsFinite expression.Parameters[parameterIndex]) then
                errors.Add(FunctionalCompilationError("NonFiniteParameter", parameterIndex, "Parameters must be finite."))
        for index = 0 to expression.Nodes.Length - 1 do
            let node = expression.Nodes[index]
            let expected = FunctionalRules.arity node.Opcode
            if expected < 0 then errors.Add(FunctionalCompilationError("UnsupportedOpcode", index, "The opcode is not enabled."))
            elif not (Enum.IsDefined(typeof<FunctionalValueType>, node.OutputType)) then errors.Add(FunctionalCompilationError("OutputType", index, "The node output type is not enabled."))
            elif (node.Opcode = FunctionalOpcode.MakeVec2) <> (node.OutputType = FunctionalValueType.Vec2) then errors.Add(FunctionalCompilationError("OutputType", index, "The opcode output type is incompatible with its payload."))
            elif node.Inputs.Length <> expected then errors.Add(FunctionalCompilationError("Arity", index, $"Expected {expected} inputs."))
            elif node.Inputs |> Seq.exists (fun input -> int input >= expression.Nodes.Length) then errors.Add(FunctionalCompilationError("InputIndex", index, "An input index is outside the node table."))
            elif node.Inputs |> Seq.exists (fun input -> int input >= index) then errors.Add(FunctionalCompilationError("FutureReference", index, "Inputs must reference earlier nodes."))
            elif node.Inputs |> Seq.exists (fun input -> expression.Nodes[int input].OutputType = FunctionalValueType.Vec2) then errors.Add(FunctionalCompilationError("InputType", index, "This opcode requires scalar inputs."))
            elif not (Single.IsFinite node.Immediate) then errors.Add(FunctionalCompilationError("NonFiniteImmediate", index, "Node immediates must be finite."))
            elif node.Opcode = FunctionalOpcode.Parameter && (node.Immediate <> MathF.Truncate node.Immediate || node.Immediate < 0.0f || node.Immediate >= single expression.Parameters.Length) then
                errors.Add(FunctionalCompilationError("ParameterIndex", index, "Parameter index is invalid."))
            else
                let depth = if node.Inputs.IsEmpty then 1 else 1 + (node.Inputs |> Seq.map (fun i -> depths[int i]) |> Seq.max)
                depths[index] <- depth
                if depth > expression.Limits.MaximumDepth then errors.Add(FunctionalCompilationError("DepthLimit", index, "Maximum depth exceeded."))
                semantic[index] <- { Operation = FunctionalContractMapping.mapOperation node; Depth = depth; IsVec2 = node.OutputType = FunctionalValueType.Vec2 }
        if errors.Count = 0 && expression.Nodes[int expression.RootNode].OutputType <> expression.OutputType then errors.Add(FunctionalCompilationError("RootType", int expression.RootNode, "Declared output type does not match the root node."))
        if errors.Count = 0 then
            let reachable = Array.create expression.Nodes.Length false
            reachable[int expression.RootNode] <- true
            for index = int expression.RootNode downto 0 do
                if reachable[index] then
                    for input in expression.Nodes[index].Inputs do reachable[int input] <- true
            for index = 0 to reachable.Length - 1 do
                if not reachable[index] then errors.Add(FunctionalCompilationError("UnreachableNode", index, "Every node must contribute to the declared root."))
        if errors.Count > 0 then FunctionalCompilationResult(null, errors.ToArray())
        else
            let parameters = expression.Parameters |> Seq.toArray
            let canonical = FunctionalCanonicalForm.create semantic parameters (int expression.RootNode) expression.EvaluationBounds
            FunctionalCompilationResult(CompiledFunctionalExpression(semantic, parameters, int expression.RootNode, expression.EvaluationBounds, canonical, expression.Limits.MaximumRenderWork, expression.OutputType, compileWork), Array.empty)

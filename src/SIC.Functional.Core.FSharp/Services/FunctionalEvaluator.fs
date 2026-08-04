namespace SIC.Functional.Core

open System
open SIC.Functional.Contracts.Expressions

[<Sealed>]
type FunctionalEvaluationResult(value: single, workUnits: uint64) =
    member _.Value = value
    member _.WorkUnits = workUnits

[<Sealed>]
type FunctionalVec2EvaluationResult(x: single, y: single, workUnits: uint64) =
    member _.X = x
    member _.Y = y
    member _.WorkUnits = workUnits

[<Sealed>]
type FunctionalEvaluationWorkspace internal (expression: CompiledFunctionalExpression) =
    let first, second = Array.zeroCreate<single> expression.NodeCount, Array.zeroCreate<single> expression.NodeCount
    member internal _.Expression = expression
    member internal _.First = first
    member internal _.Second = second

[<AbstractClass; Sealed>]
type FunctionalEvaluator private () =
    static member private EvaluateAll(expression: CompiledFunctionalExpression, workspace: FunctionalEvaluationWorkspace, x: single, y: single, t: single) =
        ArgumentNullException.ThrowIfNull expression
        ArgumentNullException.ThrowIfNull workspace
        if not (Object.ReferenceEquals(expression, workspace.Expression)) then invalidArg "workspace" "The workspace belongs to a different compiled expression."
        if not (Single.IsFinite x && Single.IsFinite y && Single.IsFinite t) then invalidArg "x" "Coordinates must be finite."
        let first, second = workspace.First, workspace.Second
        let value i = first[i]
        for index = 0 to expression.NodeCount - 1 do
            let mutable yResult = 0.0f
            let result =
                match expression.Nodes[index].Operation with
                | Constant v -> v
                | InputX -> x
                | InputY -> y
                | InputT -> t
                | Parameter p -> expression.Parameters[p]
                | Add(a,b) -> value a + value b
                | Subtract(a,b) -> value a - value b
                | Multiply(a,b) -> value a * value b
                | Minimum(a,b) -> min (value a) (value b)
                | Maximum(a,b) -> max (value a) (value b)
                | Absolute a -> abs (value a)
                | CircleSdf(xi,yi,cxi,cyi,ri) ->
                    let dx, dy = value xi - value cxi, value yi - value cyi
                    MathF.Sqrt(dx * dx + dy * dy) - value ri
                | RectangleSdf(xi,yi,cxi,cyi,hxi,hyi) ->
                    let dx, dy = abs (value xi - value cxi) - value hxi, abs (value yi - value cyi) - value hyi
                    MathF.Sqrt(max dx 0.0f * max dx 0.0f + max dy 0.0f * max dy 0.0f) + min (max dx dy) 0.0f
                | SegmentSdf(xi,yi,axi,ayi,bxi,byi,ri) ->
                    let px, py = value xi - value axi, value yi - value ayi
                    let bax, bay = value bxi - value axi, value byi - value ayi
                    let denominator = bax * bax + bay * bay
                    let h = if denominator = 0.0f then 0.0f else Math.Clamp((px * bax + py * bay) / denominator, 0.0f, 1.0f)
                    let dx, dy = px - bax * h, py - bay * h
                    MathF.Sqrt(dx * dx + dy * dy) - value ri
                | MakeVec2(xi,yi) -> yResult <- value yi; value xi
            if not (Single.IsFinite result && Single.IsFinite yResult) then raise (ArithmeticException($"Node {index} produced a non-finite value."))
            first[index] <- if result = 0.0f then 0.0f else result
            second[index] <- if yResult = 0.0f then 0.0f else yResult
        ()

    static member CreateWorkspace(expression: CompiledFunctionalExpression) =
        ArgumentNullException.ThrowIfNull expression
        FunctionalEvaluationWorkspace(expression)

    static member Evaluate(expression: CompiledFunctionalExpression, x: single, y: single) =
        let workspace = FunctionalEvaluator.CreateWorkspace(expression)
        FunctionalEvaluator.Evaluate(expression, workspace, x, y)

    static member Evaluate(expression: CompiledFunctionalExpression, workspace: FunctionalEvaluationWorkspace, x: single, y: single) =
        let value = FunctionalEvaluator.EvaluateValue(expression, workspace, x, y)
        FunctionalEvaluationResult(value, uint64 expression.NodeCount)

    static member EvaluateValue(expression: CompiledFunctionalExpression, workspace: FunctionalEvaluationWorkspace, x: single, y: single) =
        ArgumentNullException.ThrowIfNull expression
        if expression.OutputType <> FunctionalValueType.Scalar then invalidArg "expression" "A scalar expression is required."
        FunctionalEvaluator.EvaluateAll(expression, workspace, x, y, 0.0f)
        workspace.First[expression.Root]

    static member EvaluateVec2(expression: CompiledFunctionalExpression, t: single) =
        let workspace = FunctionalEvaluator.CreateWorkspace(expression)
        FunctionalEvaluator.EvaluateVec2(expression, workspace, t)

    static member EvaluateVec2(expression: CompiledFunctionalExpression, workspace: FunctionalEvaluationWorkspace, t: single) =
        ArgumentNullException.ThrowIfNull expression
        if expression.OutputType <> FunctionalValueType.Vec2 then invalidArg "expression" "A Vec2 expression is required."
        FunctionalEvaluator.EvaluateAll(expression, workspace, 0.0f, 0.0f, t)
        FunctionalVec2EvaluationResult(workspace.First[expression.Root], workspace.Second[expression.Root], uint64 expression.NodeCount)

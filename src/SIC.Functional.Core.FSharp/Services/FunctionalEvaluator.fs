namespace SIC.Functional.Core

open System

[<Sealed>]
type FunctionalEvaluationResult(value: single, workUnits: uint64) =
    member _.Value = value
    member _.WorkUnits = workUnits

[<AbstractClass; Sealed>]
type FunctionalEvaluator private () =
    static member Evaluate(expression: CompiledFunctionalExpression, x: single, y: single) =
        ArgumentNullException.ThrowIfNull expression
        if not (Single.IsFinite x && Single.IsFinite y) then invalidArg "x" "Coordinates must be finite."
        let values = Array.zeroCreate expression.NodeCount
        let value i = values[i]
        for index = 0 to expression.NodeCount - 1 do
            let result =
                match expression.Nodes[index].Operation with
                | Constant v -> v
                | InputX -> x
                | InputY -> y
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
                    let dx = abs (value xi - value cxi) - value hxi
                    let dy = abs (value yi - value cyi) - value hyi
                    MathF.Sqrt(max dx 0.0f * max dx 0.0f + max dy 0.0f * max dy 0.0f) + min (max dx dy) 0.0f
                | SegmentSdf(xi,yi,axi,ayi,bxi,byi,ri) ->
                    let px, py = value xi - value axi, value yi - value ayi
                    let bax, bay = value bxi - value axi, value byi - value ayi
                    let denominator = bax * bax + bay * bay
                    let h = if denominator = 0.0f then 0.0f else Math.Clamp((px * bax + py * bay) / denominator, 0.0f, 1.0f)
                    let dx, dy = px - bax * h, py - bay * h
                    MathF.Sqrt(dx * dx + dy * dy) - value ri
            if not (Single.IsFinite result) then raise (ArithmeticException($"Node {index} produced a non-finite value."))
            values[index] <- result
        FunctionalEvaluationResult(values[expression.Root], uint64 expression.NodeCount)

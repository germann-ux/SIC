namespace SIC.Functional.Core

open System
open SIC.Functional.Contracts.Geometry

[<Sealed>]
type CompiledFunctionalExpression internal (nodes: SemanticNode array, parameters: single array, root: int, bounds: FunctionalBounds, canonical: string, maximumRenderWork: uint64) =
    member _.NodeCount = nodes.Length
    member _.MaximumDepth = nodes |> Array.maxBy (fun node -> node.Depth) |> fun node -> node.Depth
    member _.EvaluationBounds = bounds
    member _.CanonicalForm = canonical
    member _.MaximumRenderWork = maximumRenderWork
    member internal _.Nodes = nodes
    member internal _.Parameters = parameters
    member internal _.Root = root

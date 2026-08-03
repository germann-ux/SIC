namespace SIC.Core.FSharp

/// Pure queries over the internal instruction representation.
[<RequireQualifiedAccess>]
module internal SemanticRules =
    let referencedSymbol instruction =
        match instruction with
        | DrawSymbol symbolId -> Some symbolId
        | _ -> None

    let referencedPattern instruction =
        match instruction with
        | DrawPattern (patternId, _, _, _, _) -> Some patternId
        | _ -> None

    let stateStackDelta instruction =
        match instruction with
        | PushState -> 1
        | PopState -> -1
        | _ -> 0

    let terminates instruction =
        match instruction with
        | End -> true
        | _ -> false

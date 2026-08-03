namespace SIC.Functional.Core

open System.Globalization

module internal FunctionalCanonicalForm =
    let private f (value: single) = value.ToString("R", CultureInfo.InvariantCulture)
    let operation = function
        | Constant v -> $"const({f v})"
        | InputX -> "x"
        | InputY -> "y"
        | Parameter p -> $"param({p})"
        | Add(a,b) -> $"add({a},{b})"
        | Subtract(a,b) -> $"sub({a},{b})"
        | Multiply(a,b) -> $"mul({a},{b})"
        | Minimum(a,b) -> $"min({a},{b})"
        | Maximum(a,b) -> $"max({a},{b})"
        | Absolute a -> $"abs({a})"
        | CircleSdf(x,y,cx,cy,r) -> $"circle({x},{y},{cx},{cy},{r})"

    let create (nodes: SemanticNode array) (parameters: single array) root =
        let ns = nodes |> Array.mapi (fun index node -> $"{index}:{operation node.Operation}") |> String.concat ";"
        let ps = parameters |> Array.map f |> String.concat ","
        $"v1|{ns}|p:{ps}|root:{root}"

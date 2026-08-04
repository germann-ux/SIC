namespace SIC.Functional.Core

open System
open System.Globalization
open SIC.Functional.Contracts.Geometry

module internal FunctionalCanonicalForm =
    let private f (value: single) = (if value = 0.0f then 0.0f else value).ToString("R", CultureInfo.InvariantCulture)
    let private i (value: int) = value.ToString(CultureInfo.InvariantCulture)
    let operation = function
        | Constant v -> $"const({f v})"
        | InputX -> "x"
        | InputY -> "y"
        | InputT -> "t"
        | Parameter p -> $"param({p})"
        | Add(a,b) -> $"add({min a b},{max a b})"
        | Subtract(a,b) -> $"sub({a},{b})"
        | Multiply(a,b) -> $"mul({a},{b})"
        | Minimum(a,b) -> $"min({min a b},{max a b})"
        | Maximum(a,b) -> $"max({min a b},{max a b})"
        | Absolute a -> $"abs({a})"
        | CircleSdf(x,y,cx,cy,r) -> $"circle({x},{y},{cx},{cy},{r})"
        | RectangleSdf(x,y,cx,cy,hx,hy) -> $"rect({x},{y},{cx},{cy},{hx},{hy})"
        | SegmentSdf(x,y,ax,ay,bx,by,r) -> $"segment({x},{y},{ax},{ay},{bx},{by},{r})"
        | MakeVec2(x,y) -> $"vec2({x},{y})"

    let create (nodes: SemanticNode array) (parameters: single array) root (bounds: FunctionalBounds) =
        let forms = Array.zeroCreate<string> nodes.Length
        let ordered name a b =
            let left, right = forms[a], forms[b]
            if String.CompareOrdinal(left, right) <= 0 then $"{name}({left},{right})" else $"{name}({right},{left})"
        for index = 0 to nodes.Length - 1 do
            forms[index] <-
                match nodes[index].Operation with
                | Constant v -> $"const({f v})"
                | InputX -> "x"
                | InputY -> "y"
                | InputT -> "t"
                | Parameter p -> $"param({p})"
                | Add(a,b) -> ordered "add" a b
                | Subtract(a,b) -> $"sub({forms[a]},{forms[b]})"
                | Multiply(a,b) -> ordered "mul" a b
                | Minimum(a,b) -> ordered "min" a b
                | Maximum(a,b) -> ordered "max" a b
                | Absolute a -> $"abs({forms[a]})"
                | CircleSdf(x,y,cx,cy,r) -> $"circle({forms[x]},{forms[y]},{forms[cx]},{forms[cy]},{forms[r]})"
                | RectangleSdf(x,y,cx,cy,hx,hy) -> $"rect({forms[x]},{forms[y]},{forms[cx]},{forms[cy]},{forms[hx]},{forms[hy]})"
                | SegmentSdf(x,y,ax,ay,bx,by,r) -> $"segment({forms[x]},{forms[y]},{forms[ax]},{forms[ay]},{forms[bx]},{forms[by]},{forms[r]})"
                | MakeVec2(x,y) -> $"vec2({forms[x]},{forms[y]})"
        let ps = parameters |> Array.map f |> String.concat ","
        $"v1|{forms[root]}|p:{ps}|b:{i bounds.X},{i bounds.Y},{i bounds.Width},{i bounds.Height}"

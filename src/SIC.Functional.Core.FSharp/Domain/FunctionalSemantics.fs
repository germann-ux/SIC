namespace SIC.Functional.Core

type internal ScalarOperation =
    | Constant of single
    | InputX
    | InputY
    | InputT
    | Parameter of int
    | Add of int * int
    | Subtract of int * int
    | Multiply of int * int
    | Minimum of int * int
    | Maximum of int * int
    | Absolute of int
    | CircleSdf of int * int * int * int * int
    | RectangleSdf of int * int * int * int * int * int
    | SegmentSdf of int * int * int * int * int * int * int
    | MakeVec2 of int * int

type internal SemanticNode = { Operation: ScalarOperation; Depth: int; IsVec2: bool }

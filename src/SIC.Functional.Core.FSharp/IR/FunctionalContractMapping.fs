namespace SIC.Functional.Core

open System
open SIC.Functional.Contracts.Expressions

module internal FunctionalContractMapping =
    let mapOperation (node: FunctionalNode) =
        let i n = int node.Inputs[n]
        match node.Opcode with
        | FunctionalOpcode.Constant -> Constant node.Immediate
        | FunctionalOpcode.InputX -> InputX
        | FunctionalOpcode.InputY -> InputY
        | FunctionalOpcode.InputT -> InputT
        | FunctionalOpcode.Parameter -> Parameter(int node.Immediate)
        | FunctionalOpcode.Add -> Add(i 0, i 1)
        | FunctionalOpcode.Subtract -> Subtract(i 0, i 1)
        | FunctionalOpcode.Multiply -> Multiply(i 0, i 1)
        | FunctionalOpcode.Minimum -> Minimum(i 0, i 1)
        | FunctionalOpcode.Maximum -> Maximum(i 0, i 1)
        | FunctionalOpcode.Absolute -> Absolute(i 0)
        | FunctionalOpcode.CircleSdf -> CircleSdf(i 0, i 1, i 2, i 3, i 4)
        | FunctionalOpcode.RectangleSdf -> RectangleSdf(i 0, i 1, i 2, i 3, i 4, i 5)
        | FunctionalOpcode.SegmentSdf -> SegmentSdf(i 0, i 1, i 2, i 3, i 4, i 5, i 6)
        | FunctionalOpcode.MakeVec2 -> MakeVec2(i 0, i 1)
        | value -> invalidArg "node" $"Unsupported opcode {value}."

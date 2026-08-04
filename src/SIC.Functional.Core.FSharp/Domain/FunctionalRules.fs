namespace SIC.Functional.Core

open SIC.Functional.Contracts.Expressions

module internal FunctionalRules =
    let arity opcode =
        match opcode with
        | FunctionalOpcode.Constant | FunctionalOpcode.InputX | FunctionalOpcode.InputY | FunctionalOpcode.InputT | FunctionalOpcode.Parameter -> 0
        | FunctionalOpcode.Absolute -> 1
        | FunctionalOpcode.Add | FunctionalOpcode.Subtract | FunctionalOpcode.Multiply
        | FunctionalOpcode.Minimum | FunctionalOpcode.Maximum -> 2
        | FunctionalOpcode.CircleSdf -> 5
        | FunctionalOpcode.RectangleSdf -> 6
        | FunctionalOpcode.SegmentSdf -> 7
        | FunctionalOpcode.MakeVec2 -> 2
        | _ -> -1

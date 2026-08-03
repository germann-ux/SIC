namespace SIC.Core.FSharp

open System
open SIC.Contracts.Enums
open SIC.Contracts.Models
open SIC.Contracts.Models.Payloads

/// The single explicit mapping boundary between public C# contracts and the F# semantic IR.
[<AbstractClass; Sealed>]
type SemanticContractMapper private () =
    static member FromContract(instruction: SicInstruction) : SemanticInstruction =
        ArgumentNullException.ThrowIfNull instruction

        match instruction.Opcode, instruction.Payload with
        | SicOpcode.End, (:? EndPayload) -> End
        | SicOpcode.Clear, (:? ClearPayload as p) -> Clear p.Color
        | SicOpcode.FillRect, (:? FillRectPayload as p) -> FillRect (p.X, p.Y, p.Width, p.Height, p.Color)
        | SicOpcode.FillRoundRect, (:? FillRoundRectPayload as p) -> FillRoundRect (p.X, p.Y, p.Width, p.Height, p.Radius, p.Color)
        | SicOpcode.FillCircle, (:? FillCirclePayload as p) -> FillCircle (p.CenterX, p.CenterY, p.Radius, p.Color)
        | SicOpcode.FillPolygon, (:? FillPolygonPayload as p) -> FillPolygon (Array.ofSeq p.Points, p.Color)
        | SicOpcode.FillLinearGradient, (:? FillLinearGradientPayload as p) ->
            FillLinearGradient (p.RegionX, p.RegionY, p.RegionWidth, p.RegionHeight, p.X0, p.Y0, p.X1, p.Y1, p.Color0, p.Color1)
        | SicOpcode.PushState, (:? PushStatePayload) -> PushState
        | SicOpcode.PopState, (:? PopStatePayload) -> PopState
        | SicOpcode.Translate, (:? TranslatePayload as p) -> Translate (p.DeltaX, p.DeltaY)
        | SicOpcode.Scale, (:? ScalePayload as p) -> Scale (p.ScaleX, p.ScaleY)
        | SicOpcode.SetClipRect, (:? SetClipRectPayload as p) -> SetClipRect (p.X, p.Y, p.Width, p.Height)
        | SicOpcode.DrawSymbol, (:? DrawSymbolPayload as p) -> DrawSymbol p.SymbolId
        | SicOpcode.DrawPattern, (:? DrawPatternPayload as p) -> DrawPattern (p.PatternId, p.X, p.Y, p.Width, p.Height)
        | opcode, (:? RawPayload as p) -> Raw (opcode, Array.copy p.Data)
        | opcode, payload -> InvalidContract (opcode, payload)

    static member ToContract(instruction: SemanticInstruction) : SicInstruction =
        match instruction with
        | End -> SicInstruction(SicOpcode.End, EndPayload.Instance)
        | Clear color -> SicInstruction(SicOpcode.Clear, ClearPayload(color))
        | FillRect (x, y, width, height, color) -> SicInstruction(SicOpcode.FillRect, FillRectPayload(x, y, width, height, color))
        | FillRoundRect (x, y, width, height, radius, color) ->
            SicInstruction(SicOpcode.FillRoundRect, FillRoundRectPayload(x, y, width, height, radius, color))
        | FillCircle (centerX, centerY, radius, color) -> SicInstruction(SicOpcode.FillCircle, FillCirclePayload(centerX, centerY, radius, color))
        | FillPolygon (points, color) -> SicInstruction(SicOpcode.FillPolygon, FillPolygonPayload(Array.copy points, color))
        | FillLinearGradient (regionX, regionY, regionWidth, regionHeight, x0, y0, x1, y1, color0, color1) ->
            let payload =
                FillLinearGradientPayload(
                    regionX, regionY, regionWidth, regionHeight, x0, y0, x1, y1, color0, color1)
            SicInstruction(SicOpcode.FillLinearGradient, payload)
        | PushState -> SicInstruction(SicOpcode.PushState, PushStatePayload.Instance)
        | PopState -> SicInstruction(SicOpcode.PopState, PopStatePayload.Instance)
        | Translate (deltaX, deltaY) -> SicInstruction(SicOpcode.Translate, TranslatePayload(deltaX, deltaY))
        | Scale (scaleX, scaleY) -> SicInstruction(SicOpcode.Scale, ScalePayload(scaleX, scaleY))
        | SetClipRect (x, y, width, height) -> SicInstruction(SicOpcode.SetClipRect, SetClipRectPayload(x, y, width, height))
        | DrawSymbol symbolId -> SicInstruction(SicOpcode.DrawSymbol, DrawSymbolPayload(symbolId))
        | DrawPattern (patternId, x, y, width, height) -> SicInstruction(SicOpcode.DrawPattern, DrawPatternPayload(patternId, x, y, width, height))
        | Raw (opcode, data) -> SicInstruction(opcode, RawPayload(Array.copy data))
        | InvalidContract (opcode, payload) -> SicInstruction(opcode, payload)

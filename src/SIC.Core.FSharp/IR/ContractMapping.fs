namespace SIC.Core.FSharp

open System
open SIC.Contracts.Enums
open SIC.Contracts.Models
open SIC.Contracts.Models.Payloads

/// The single explicit mapping boundary between public C# contracts and the F# semantic IR.
[<AbstractClass; Sealed>]
type internal SemanticContractMapper private () =
    static member TryFromContract(instruction: SicInstruction) : SemanticInstruction option =
        ArgumentNullException.ThrowIfNull instruction

        match instruction.Opcode, instruction.Payload with
        | SicOpcode.End, (:? EndPayload) -> Some End
        | SicOpcode.Clear, (:? ClearPayload as p) -> Some (Clear p.Color)
        | SicOpcode.FillRect, (:? FillRectPayload as p) -> Some (FillRect (p.X, p.Y, p.Width, p.Height, p.Color))
        | SicOpcode.FillRoundRect, (:? FillRoundRectPayload as p) -> Some (FillRoundRect (p.X, p.Y, p.Width, p.Height, p.Radius, p.Color))
        | SicOpcode.FillCircle, (:? FillCirclePayload as p) -> Some (FillCircle (p.CenterX, p.CenterY, p.Radius, p.Color))
        | SicOpcode.FillPolygon, (:? FillPolygonPayload as p) -> Some (FillPolygon (Array.ofSeq p.Points, p.Color))
        | SicOpcode.FillLinearGradient, (:? FillLinearGradientPayload as p) ->
            Some (FillLinearGradient (p.RegionX, p.RegionY, p.RegionWidth, p.RegionHeight, p.X0, p.Y0, p.X1, p.Y1, p.Color0, p.Color1))
        | SicOpcode.PushState, (:? PushStatePayload) -> Some PushState
        | SicOpcode.PopState, (:? PopStatePayload) -> Some PopState
        | SicOpcode.Translate, (:? TranslatePayload as p) -> Some (Translate (p.DeltaX, p.DeltaY))
        | SicOpcode.Scale, (:? ScalePayload as p) -> Some (Scale (p.ScaleX, p.ScaleY))
        | SicOpcode.SetClipRect, (:? SetClipRectPayload as p) -> Some (SetClipRect (p.X, p.Y, p.Width, p.Height))
        | SicOpcode.DrawSymbol, (:? DrawSymbolPayload as p) -> Some (DrawSymbol p.SymbolId)
        | SicOpcode.DrawPattern, (:? DrawPatternPayload as p) -> Some (DrawPattern (p.PatternId, p.X, p.Y, p.Width, p.Height))
        | opcode, (:? RawPayload as p) when not (isNull p.Data) -> Some (Raw (opcode, Array.copy p.Data))
        | _ -> None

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

namespace SIC.Core.FSharp

open SIC.Contracts.Enums
open SIC.Contracts.Models
open SIC.Contracts.Abstractions

/// Internal, strongly typed representation of the SIC instruction set.
/// This type deliberately remains behind the C# contract boundary.
type SemanticInstruction =
    | End
    | Clear of color: SicColor
    | FillRect of x: float32 * y: float32 * width: float32 * height: float32 * color: SicColor
    | FillRoundRect of x: float32 * y: float32 * width: float32 * height: float32 * radius: float32 * color: SicColor
    | FillCircle of centerX: float32 * centerY: float32 * radius: float32 * color: SicColor
    | FillPolygon of points: SicPoint array * color: SicColor
    | FillLinearGradient of
        regionX: float32 * regionY: float32 * regionWidth: float32 * regionHeight: float32 *
        x0: float32 * y0: float32 * x1: float32 * y1: float32 * color0: SicColor * color1: SicColor
    | PushState
    | PopState
    | Translate of deltaX: float32 * deltaY: float32
    | Scale of scaleX: float32 * scaleY: float32
    | SetClipRect of x: float32 * y: float32 * width: float32 * height: float32
    | DrawSymbol of symbolId: uint16
    | DrawPattern of patternId: uint16 * x: float32 * y: float32 * width: float32 * height: float32
    | Raw of opcode: SicOpcode * data: byte array
    | InvalidContract of opcode: SicOpcode * payload: ISicInstructionPayload

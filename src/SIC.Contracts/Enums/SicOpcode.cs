namespace SIC.Contracts.Enums;

public enum SicOpcode : byte
{
    End = 0x00,
    Clear = 0x01,
    FillRect = 0x02,
    FillRoundRect = 0x03,
    FillCircle = 0x04,
    FillEllipse = 0x05,
    FillPolygon = 0x06,
    StrokeRect = 0x07,
    StrokeCircle = 0x08,
    FillLinearGradient = 0x09,
    FillRadialGradient = 0x0A,
    DefinePattern = 0x0B,
    DrawPattern = 0x0C,
    DefineSymbol = 0x0D,
    DrawSymbol = 0x0E,
    PushState = 0x0F,
    PopState = 0x10,
    Translate = 0x11,
    Scale = 0x12,
    Rotate = 0x13,
    SetClipRect = 0x14,
    FillNoise = 0x15
}

using System.Numerics;
using SIC.Contracts.Models;
using SIC.Contracts.Models.Payloads;

namespace SIC.Rendering;

public sealed class SicRenderer
{
    private readonly int _maximumExecutedInstructions;

    public SicRenderer(int maximumExecutedInstructions = SicConstants.MaximumExecutedInstructions)
    {
        if (maximumExecutedInstructions <= 0 || maximumExecutedInstructions > SicConstants.MaximumExecutedInstructions)
            throw new ArgumentOutOfRangeException(nameof(maximumExecutedInstructions));
        _maximumExecutedInstructions = maximumExecutedInstructions;
    }

    public SicImage Render(uint width, uint height, IReadOnlyList<SicInstruction> instructions) =>
        Render(width, height, instructions, new Dictionary<ushort, SicSymbol>(), new Dictionary<ushort, SicPattern>());

    public SicImage Render(uint width, uint height, IReadOnlyList<SicInstruction> instructions, IReadOnlyDictionary<ushort, SicSymbol> symbols)
        => Render(width, height, instructions, symbols, new Dictionary<ushort, SicPattern>());

    public SicImage Render(uint width, uint height, IReadOnlyList<SicInstruction> instructions,
        IReadOnlyDictionary<ushort, SicSymbol> symbols, IReadOnlyDictionary<ushort, SicPattern> patterns)
    {
        ArgumentNullException.ThrowIfNull(instructions);
        ArgumentNullException.ThrowIfNull(symbols);
        ArgumentNullException.ThrowIfNull(patterns);
        SicImage image = new(width, height);
        ExecutionContext context = new(image, symbols, patterns, _maximumExecutedInstructions);
        Execute(instructions, context, 0, isPatternStream: false);
        return image;
    }

    private static void Execute(IReadOnlyList<SicInstruction> instructions, ExecutionContext context, int resourceDepth, bool isPatternStream)
    {
        if (resourceDepth > SicConstants.MaximumSymbolDepth) throw new InvalidOperationException("Maximum resource invocation depth exceeded.");

        foreach (SicInstruction instruction in instructions)
        {
            if (++context.ExecutedInstructions > context.MaximumExecutedInstructions)
                throw new InvalidOperationException("Maximum executed instruction count exceeded.");
            switch (instruction.Payload)
            {
                case EndPayload:
                    return;
                case ClearPayload clear:
                    if (isPatternStream) throw new InvalidOperationException("CLEAR is prohibited inside pattern streams.");
                    context.Image.Clear(clear.Color);
                    break;
                case FillRectPayload rect:
                    Rasterize(context, rect.X, rect.Y, rect.Width, rect.Height,
                        (x, y) => x >= rect.X && x < rect.X + rect.Width && y >= rect.Y && y < rect.Y + rect.Height,
                        (_, _) => rect.Color);
                    break;
                case FillRoundRectPayload round:
                    Rasterize(context, round.X, round.Y, round.Width, round.Height,
                        (x, y) => InRoundRect(x, y, round), (_, _) => round.Color);
                    break;
                case FillCirclePayload circle:
                    Rasterize(context, circle.CenterX - circle.Radius, circle.CenterY - circle.Radius, circle.Radius * 2, circle.Radius * 2,
                        (x, y) => Squared(x - circle.CenterX) + Squared(y - circle.CenterY) <= Squared(circle.Radius), (_, _) => circle.Color);
                    break;
                case FillPolygonPayload polygon:
                    RasterizePolygon(context, polygon);
                    break;
                case FillLinearGradientPayload gradient:
                    RasterizeGradient(context, gradient);
                    break;
                case PushStatePayload:
                    if (context.Stack.Count >= SicConstants.MaximumStateDepth)
                        throw new InvalidOperationException("Maximum graphics state depth exceeded.");
                    context.Stack.Push(context.State);
                    break;
                case PopStatePayload:
                    if (context.Stack.Count == 0) throw new InvalidOperationException("POP_STATE cannot operate on an empty stack.");
                    context.State = context.Stack.Pop();
                    break;
                case TranslatePayload translate:
                    context.State = context.State with { Transform = context.State.Transform * Matrix3x2.CreateTranslation(translate.DeltaX, translate.DeltaY) };
                    break;
                case ScalePayload scale:
                    context.State = context.State with { Transform = context.State.Transform * Matrix3x2.CreateScale(scale.ScaleX, scale.ScaleY) };
                    break;
                case SetClipRectPayload clip:
                    context.State = context.State with { Clip = TransformRectangle(clip.X, clip.Y, clip.Width, clip.Height, context.State.Transform) };
                    break;
                case DrawSymbolPayload draw:
                    if (!context.Symbols.TryGetValue(draw.SymbolId, out SicSymbol? symbol)) throw new InvalidOperationException($"Symbol {draw.SymbolId} does not exist.");
                    Execute(symbol.Instructions, context, resourceDepth + 1, isPatternStream);
                    break;
                case DrawPatternPayload pattern:
                    if (!context.Patterns.TryGetValue(pattern.PatternId, out SicPattern? tile)) throw new InvalidOperationException($"Pattern {pattern.PatternId} does not exist.");
                    if (tile.TileWidth <= 0 || tile.TileHeight <= 0) throw new InvalidOperationException("Pattern tile dimensions must be positive.");
                    int columns = PatternTileCount(pattern.Width, tile.TileWidth);
                    int rows = PatternTileCount(pattern.Height, tile.TileHeight);
                    if ((long)columns * rows > context.MaximumExecutedInstructions - context.ExecutedInstructions)
                        throw new InvalidOperationException("Pattern expansion exceeds the execution budget.");
                    GraphicsState patternState = context.State;
                    context.PatternClips.Push(TransformRectangle(pattern.X, pattern.Y, pattern.Width, pattern.Height, patternState.Transform));
                    for (int row = 0; row < rows; row++)
                        for (int column = 0; column < columns; column++)
                        {
                            if (++context.ExecutedInstructions > context.MaximumExecutedInstructions)
                                throw new InvalidOperationException("Pattern expansion exceeds the execution budget.");
                            float x = pattern.X + (column * tile.TileWidth);
                            float y = pattern.Y + (row * tile.TileHeight);
                            context.State = patternState with { Transform = Matrix3x2.CreateTranslation(x, y) * patternState.Transform };
                            Execute(tile.Instructions, context, resourceDepth + 1, isPatternStream: true);
                        }
                    context.PatternClips.Pop();
                    context.State = patternState;
                    break;
            }
        }
    }

    private static void RasterizePolygon(ExecutionContext context, FillPolygonPayload polygon)
    {
        float minX = polygon.Points.Min(p => p.X);
        float minY = polygon.Points.Min(p => p.Y);
        float maxX = polygon.Points.Max(p => p.X);
        float maxY = polygon.Points.Max(p => p.Y);
        Rasterize(context, minX, minY, maxX - minX, maxY - minY,
            (x, y) => InPolygon(x, y, polygon.Points), (_, _) => polygon.Color);
    }

    private static void RasterizeGradient(ExecutionContext context, FillLinearGradientPayload gradient)
    {
        float dx = gradient.X1 - gradient.X0;
        float dy = gradient.Y1 - gradient.Y0;
        float lengthSquared = (dx * dx) + (dy * dy);
        Rasterize(context, gradient.RegionX, gradient.RegionY, gradient.RegionWidth, gradient.RegionHeight,
            (x, y) => x >= gradient.RegionX && x < gradient.RegionX + gradient.RegionWidth && y >= gradient.RegionY && y < gradient.RegionY + gradient.RegionHeight,
            (x, y) => lengthSquared == 0 ? gradient.Color0 : Interpolate(gradient.Color0, gradient.Color1,
                Math.Clamp((((x - gradient.X0) * dx) + ((y - gradient.Y0) * dy)) / lengthSquared, 0, 1)));
    }

    private static void Rasterize(ExecutionContext context, float x, float y, float width, float height,
        Func<float, float, bool> contains, Func<float, float, SicColor> colorAt)
    {
        if (!Matrix3x2.Invert(context.State.Transform, out Matrix3x2 inverse)) throw new InvalidOperationException("Active transform is not invertible.");
        SicPoint[] bounds = TransformRectangle(x, y, width, height, context.State.Transform);
        float minX = bounds.Min(point => point.X);
        float minY = bounds.Min(point => point.Y);
        float maxX = bounds.Max(point => point.X);
        float maxY = bounds.Max(point => point.Y);
        if (!float.IsFinite(minX) || !float.IsFinite(minY) || !float.IsFinite(maxX) || !float.IsFinite(maxY))
            throw new InvalidOperationException("Transformed primitive bounds are not finite.");

        int startX = (int)MathF.Floor(Math.Clamp(minX, 0f, (float)context.Image.Width));
        int startY = (int)MathF.Floor(Math.Clamp(minY, 0f, (float)context.Image.Height));
        int endX = (int)MathF.Ceiling(Math.Clamp(maxX, 0f, (float)context.Image.Width));
        int endY = (int)MathF.Ceiling(Math.Clamp(maxY, 0f, (float)context.Image.Height));

        for (int py = startY; py < endY; py++)
        {
            for (int px = startX; px < endX; px++)
            {
                float deviceX = px + 0.5f;
                float deviceY = py + 0.5f;
                if (context.State.Clip is not null && !InPolygon(deviceX, deviceY, context.State.Clip)) continue;
                if (context.PatternClips.Any(clip => !InPolygon(deviceX, deviceY, clip))) continue;
                Vector2 local = Vector2.Transform(new Vector2(deviceX, deviceY), inverse);
                if (contains(local.X, local.Y)) context.Image.BlendPixel(px, py, colorAt(local.X, local.Y));
            }
        }
    }

    private static bool InRoundRect(float x, float y, FillRoundRectPayload rect)
    {
        if (x < rect.X || x >= rect.X + rect.Width || y < rect.Y || y >= rect.Y + rect.Height) return false;
        float nearestX = Math.Clamp(x, rect.X + rect.Radius, rect.X + rect.Width - rect.Radius);
        float nearestY = Math.Clamp(y, rect.Y + rect.Radius, rect.Y + rect.Height - rect.Radius);
        return Squared(x - nearestX) + Squared(y - nearestY) <= Squared(rect.Radius);
    }

    private static bool InPolygon(float x, float y, IReadOnlyList<SicPoint> points)
    {
        bool inside = false;
        for (int i = 0, j = points.Count - 1; i < points.Count; j = i++)
        {
            SicPoint a = points[i];
            SicPoint b = points[j];
            if (((a.Y > y) != (b.Y > y)) && x < ((b.X - a.X) * (y - a.Y) / (b.Y - a.Y)) + a.X) inside = !inside;
        }
        return inside;
    }

    private static SicPoint[] TransformRectangle(float x, float y, float width, float height, Matrix3x2 transform) =>
        [Transform(x, y, transform), Transform(x + width, y, transform), Transform(x + width, y + height, transform), Transform(x, y + height, transform)];

    private static SicPoint Transform(float x, float y, Matrix3x2 transform)
    {
        Vector2 point = Vector2.Transform(new Vector2(x, y), transform);
        return new SicPoint(point.X, point.Y);
    }

    private static SicColor Interpolate(SicColor a, SicColor b, float t) => new(
        Lerp(a.Red, b.Red, t), Lerp(a.Green, b.Green, t), Lerp(a.Blue, b.Blue, t), Lerp(a.Alpha, b.Alpha, t));

    private static byte Lerp(byte a, byte b, float t) => (byte)Math.Clamp((int)MathF.Round(a + ((b - a) * t)), 0, 255);
    private static float Squared(float value) => value * value;

    private static int PatternTileCount(float extent, float tileExtent)
    {
        double count = Math.Ceiling((double)extent / tileExtent);
        if (!double.IsFinite(count) || count < 1 || count > SicConstants.MaximumExecutedInstructions)
            throw new InvalidOperationException("Pattern tile count is outside the operational limits.");
        return (int)count;
    }

    private sealed class ExecutionContext(SicImage image, IReadOnlyDictionary<ushort, SicSymbol> symbols,
        IReadOnlyDictionary<ushort, SicPattern> patterns, int maximumExecutedInstructions)
    {
        public SicImage Image { get; } = image;
        public IReadOnlyDictionary<ushort, SicSymbol> Symbols { get; } = symbols;
        public IReadOnlyDictionary<ushort, SicPattern> Patterns { get; } = patterns;
        public Stack<GraphicsState> Stack { get; } = new();
        public Stack<IReadOnlyList<SicPoint>> PatternClips { get; } = new();
        public GraphicsState State { get; set; } = new(Matrix3x2.Identity, null);
        public int ExecutedInstructions { get; set; }
        public int MaximumExecutedInstructions { get; } = maximumExecutedInstructions;
    }

    private sealed record GraphicsState(Matrix3x2 Transform, IReadOnlyList<SicPoint>? Clip);
}

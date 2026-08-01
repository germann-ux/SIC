using SIC.Contracts.Enums;
using SIC.Contracts.Models;
using SIC.Contracts.Models.Payloads;

namespace SIC.Validation;

public sealed class SicProgramValidator
{
    public ValidationResult Validate(SicProgram program)
    {
        ArgumentNullException.ThrowIfNull(program);
        List<string> errors = new();
        ValidateHeader(program.Header, errors);
        ValidateResources(program, errors);
        ValidateStream(program.Instructions, program.SymbolTable, program.PatternTable, requireEnd: true, isPattern: false, "CODE", errors);

        foreach (SicSymbol symbol in program.SymbolTable.Values)
        {
            ValidateSymbol(symbol, program.SymbolTable, program.PatternTable, errors);
        }
        foreach (SicPattern pattern in program.PatternTable.Values)
            ValidatePattern(pattern, program.SymbolTable, program.PatternTable, errors);
        ValidateSymbolCycles(program.SymbolTable, errors);
        return errors.Count == 0 ? ValidationResult.Success : new ValidationResult(false, errors);
    }

    private static void ValidateHeader(SicHeader h, List<string> errors)
    {
        if (h.Magic != SicConstants.Magic) errors.Add("Header magic must be SIC0.");
        if (h.VersionMajor != SicConstants.VersionMajor || h.VersionMinor != SicConstants.VersionMinor) errors.Add("Unsupported SIC version.");
        if (h.Endianness != SicConstants.EndiannessLittle) errors.Add("Only little-endian files are supported.");
        if (h.HeaderSize != SicConstants.HeaderSize) errors.Add("HeaderSize must be 24 bytes in v0.1.");
        if (h.CanvasWidth == 0 || h.CanvasHeight == 0) errors.Add("Canvas dimensions must be greater than zero.");
        if (h.CanvasWidth > SicConstants.MaximumCanvasDimension || h.CanvasHeight > SicConstants.MaximumCanvasDimension
            || (ulong)h.CanvasWidth * h.CanvasHeight > SicConstants.MaximumCanvasPixels)
            errors.Add("Canvas dimensions exceed the minimal profile operational limits.");
        if (h.Reserved != 0) errors.Add("Header reserved field must be zero.");

        uint supported = SicConstants.GlobalFlagUsesAlpha | SicConstants.GlobalFlagUsesPalette | SicConstants.GlobalFlagHasSymbols | SicConstants.GlobalFlagHasPatterns;
        if ((h.GlobalFlags & ~supported) != 0) errors.Add("GlobalFlags contains unsupported bits for the minimal profile.");
    }

    private static void ValidateResources(SicProgram program, List<string> errors)
    {
        if (program.SymbolTable.Count > SicConstants.MaximumSymbols) errors.Add("Symbol count exceeds the operational limit.");
        if (program.PatternTable.Count > SicConstants.MaximumPatterns) errors.Add("Pattern count exceeds the operational limit.");
        bool usesPalette = (program.Header.GlobalFlags & SicConstants.GlobalFlagUsesPalette) != 0;
        if (usesPalette && program.ColorPalette.Count == 0) errors.Add("USES_PALETTE requires a non-empty materialized palette.");
        if (!usesPalette && program.ColorPalette.Count != 0) errors.Add("A materialized palette requires USES_PALETTE.");
        if (program.ColorPalette.Count > SicConstants.MaximumPaletteColors) errors.Add("Palette count exceeds the operational limit.");
        bool hasSymbols = (program.Header.GlobalFlags & SicConstants.GlobalFlagHasSymbols) != 0;
        if (hasSymbols != (program.SymbolTable.Count != 0)) errors.Add("HAS_SYMBOLS does not match the materialized symbol table.");
        bool hasPatterns = (program.Header.GlobalFlags & SicConstants.GlobalFlagHasPatterns) != 0;
        if (hasPatterns != (program.PatternTable.Count != 0)) errors.Add("HAS_PATTERNS does not match the materialized pattern table.");
    }

    private static void ValidateSymbol(SicSymbol symbol, IReadOnlyDictionary<ushort, SicSymbol> symbols,
        IReadOnlyDictionary<ushort, SicPattern> patterns, List<string> errors)
    {
        if (!Finite(symbol.BoundsX, symbol.BoundsY, symbol.BoundsWidth, symbol.BoundsHeight))
            errors.Add($"SYMB {symbol.Id} contains non-finite bounds.");
        if (symbol.BoundsWidth < 0 || symbol.BoundsHeight < 0)
            errors.Add($"SYMB {symbol.Id} bounds width and height cannot be negative.");
        ValidateStream(symbol.Instructions, symbols, patterns, requireEnd: false, isPattern: false, $"SYMB {symbol.Id}", errors);
    }

    private static void ValidatePattern(SicPattern pattern, IReadOnlyDictionary<ushort, SicSymbol> symbols,
        IReadOnlyDictionary<ushort, SicPattern> patterns, List<string> errors)
    {
        if (!Finite(pattern.TileWidth, pattern.TileHeight) || pattern.TileWidth <= 0 || pattern.TileHeight <= 0)
            errors.Add($"PATT {pattern.Id} tile dimensions must be finite and positive.");
        ValidateStream(pattern.Instructions, symbols, patterns, requireEnd: false, isPattern: true, $"PATT {pattern.Id}", errors);
        if (ReferencesClear(pattern.Instructions, symbols, patterns, new HashSet<ushort>(), new HashSet<ushort> { pattern.Id }))
            errors.Add($"PATT {pattern.Id} reaches CLEAR through a resource reference; CLEAR is prohibited in patterns.");
    }

    private static bool ReferencesClear(IReadOnlyList<SicInstruction> instructions,
        IReadOnlyDictionary<ushort, SicSymbol> symbols, IReadOnlyDictionary<ushort, SicPattern> patterns,
        HashSet<ushort> visitedSymbols, HashSet<ushort> visitedPatterns)
    {
        foreach (SicInstruction instruction in instructions)
        {
            if (instruction.Opcode == SicOpcode.Clear) return true;
            if (instruction.Payload is DrawSymbolPayload drawSymbol
                && symbols.TryGetValue(drawSymbol.SymbolId, out SicSymbol? symbol)
                && visitedSymbols.Add(symbol.Id)
                && ReferencesClear(symbol.Instructions, symbols, patterns, visitedSymbols, visitedPatterns)) return true;
            if (instruction.Payload is DrawPatternPayload drawPattern
                && patterns.TryGetValue(drawPattern.PatternId, out SicPattern? pattern)
                && visitedPatterns.Add(pattern.Id)
                && ReferencesClear(pattern.Instructions, symbols, patterns, visitedSymbols, visitedPatterns)) return true;
        }
        return false;
    }

    private static void ValidateStream(IReadOnlyList<SicInstruction> instructions, IReadOnlyDictionary<ushort, SicSymbol> symbols,
        IReadOnlyDictionary<ushort, SicPattern> patterns, bool requireEnd, bool isPattern, string context, List<string> errors)
    {
        if (requireEnd && instructions.Count == 0)
        {
            errors.Add($"{context} instruction stream cannot be empty.");
            return;
        }

        int endCount = 0;
        int stackDepth = 0;
        if (instructions.Count > SicConstants.MaximumInstructionsPerStream)
            errors.Add($"{context} exceeds the instruction limit.");
        foreach ((SicInstruction instruction, int index) in instructions.Select((value, index) => (value, index)))
        {
            if (!IsSupportedOpcode(instruction.Opcode))
            {
                errors.Add($"Opcode {instruction.Opcode} is not supported in the minimal profile ({context}).");
                continue;
            }
            if (instruction.Opcode == SicOpcode.End)
            {
                endCount++;
                if (!requireEnd) errors.Add($"END is prohibited in {context}.");
                if (index != instructions.Count - 1) errors.Add($"END must be the last logical instruction in {context}.");
            }
            if (instruction.Opcode == SicOpcode.PushState && ++stackDepth > SicConstants.MaximumStateDepth)
                errors.Add($"{context} exceeds the state stack depth limit.");
            if (instruction.Opcode == SicOpcode.PopState && --stackDepth < 0)
            {
                errors.Add($"POP_STATE has no matching PUSH_STATE in {context}.");
                stackDepth = 0;
            }
            if (isPattern && instruction.Opcode == SicOpcode.Clear) errors.Add($"CLEAR is prohibited in {context}.");
            ValidatePayload(instruction, symbols, patterns, context, errors);
        }
        if (stackDepth != 0) errors.Add($"{context} has {stackDepth} unmatched PUSH_STATE instruction(s).");
        if (requireEnd && endCount != 1) errors.Add($"{context} must contain exactly one END instruction.");
        if (!requireEnd && endCount != 0) errors.Add($"{context} must not contain END.");
    }

    private static bool IsSupportedOpcode(SicOpcode opcode) => opcode is
        SicOpcode.End or SicOpcode.Clear or SicOpcode.FillRect or SicOpcode.FillRoundRect or
        SicOpcode.FillCircle or SicOpcode.FillPolygon or SicOpcode.FillLinearGradient or
        SicOpcode.DrawPattern or SicOpcode.DrawSymbol or SicOpcode.PushState or SicOpcode.PopState or
        SicOpcode.Translate or SicOpcode.Scale or SicOpcode.SetClipRect;

    private static void ValidatePayload(SicInstruction instruction, IReadOnlyDictionary<ushort, SicSymbol> symbols,
        IReadOnlyDictionary<ushort, SicPattern> patterns, string context, List<string> errors)
    {
        switch (instruction.Opcode)
        {
            case SicOpcode.End when instruction.Payload is not EndPayload:
            case SicOpcode.Clear when instruction.Payload is not ClearPayload:
            case SicOpcode.PushState when instruction.Payload is not PushStatePayload:
            case SicOpcode.PopState when instruction.Payload is not PopStatePayload:
                errors.Add($"{instruction.Opcode} payload is invalid in {context}.");
                break;
            case SicOpcode.FillRect:
                if (instruction.Payload is not FillRectPayload rect) errors.Add("FILL_RECT payload is invalid.");
                else ValidateRect(rect.X, rect.Y, rect.Width, rect.Height, "FILL_RECT", errors);
                break;
            case SicOpcode.FillRoundRect:
                if (instruction.Payload is not FillRoundRectPayload round) errors.Add("FILL_ROUND_RECT payload is invalid.");
                else
                {
                    ValidateRect(round.X, round.Y, round.Width, round.Height, "FILL_ROUND_RECT", errors);
                    if (!Finite(round.Radius) || round.Radius < 0 || round.Radius > MathF.Min(round.Width, round.Height) / 2)
                        errors.Add("FILL_ROUND_RECT radius must be finite and between zero and half its shortest side.");
                }
                break;
            case SicOpcode.FillCircle:
                if (instruction.Payload is not FillCirclePayload circle) errors.Add("FILL_CIRCLE payload is invalid.");
                else if (!Finite(circle.CenterX, circle.CenterY, circle.Radius) || circle.Radius <= 0) errors.Add("FILL_CIRCLE requires finite coordinates and a positive radius.");
                break;
            case SicOpcode.FillPolygon:
                if (instruction.Payload is not FillPolygonPayload polygon) errors.Add("FILL_POLYGON payload is invalid.");
                else if (polygon.Points.Count < 3 || polygon.Points.Any(p => !Finite(p.X, p.Y))) errors.Add("FILL_POLYGON requires at least three finite points.");
                break;
            case SicOpcode.FillLinearGradient:
                if (instruction.Payload is not FillLinearGradientPayload gradient) errors.Add("FILL_LINEAR_GRADIENT payload is invalid.");
                else
                {
                    ValidateRect(gradient.RegionX, gradient.RegionY, gradient.RegionWidth, gradient.RegionHeight, "FILL_LINEAR_GRADIENT", errors);
                    if (!Finite(gradient.X0, gradient.Y0, gradient.X1, gradient.Y1)) errors.Add("FILL_LINEAR_GRADIENT axis must be finite.");
                }
                break;
            case SicOpcode.DrawSymbol:
                if (instruction.Payload is not DrawSymbolPayload draw) errors.Add("DRAW_SYMBOL payload is invalid.");
                else if (!symbols.ContainsKey(draw.SymbolId)) errors.Add($"DRAW_SYMBOL references missing symbol {draw.SymbolId}.");
                break;
            case SicOpcode.DrawPattern:
                if (instruction.Payload is not DrawPatternPayload pattern) errors.Add("DRAW_PATTERN payload is invalid.");
                else
                {
                    ValidateRect(pattern.X, pattern.Y, pattern.Width, pattern.Height, "DRAW_PATTERN", errors);
                    if (!patterns.ContainsKey(pattern.PatternId)) errors.Add($"DRAW_PATTERN references missing pattern {pattern.PatternId}.");
                }
                break;
            case SicOpcode.Translate:
                if (instruction.Payload is not TranslatePayload translate || !Finite(translate.DeltaX, translate.DeltaY)) errors.Add("TRANSLATE requires finite deltas.");
                break;
            case SicOpcode.Scale:
                if (instruction.Payload is not ScalePayload scale || !Finite(scale.ScaleX, scale.ScaleY) || scale.ScaleX == 0 || scale.ScaleY == 0) errors.Add("SCALE requires finite, non-zero factors.");
                break;
            case SicOpcode.SetClipRect:
                if (instruction.Payload is not SetClipRectPayload clip) errors.Add("SET_CLIP_RECT payload is invalid.");
                else ValidateRect(clip.X, clip.Y, clip.Width, clip.Height, "SET_CLIP_RECT", errors);
                break;
        }
    }

    private static void ValidateRect(float x, float y, float width, float height, string name, List<string> errors)
    {
        if (!Finite(x, y, width, height)) errors.Add($"{name} contains non-finite values.");
        if (width <= 0 || height <= 0) errors.Add($"{name} width and height must be greater than zero.");
    }

    private static bool Finite(params float[] values) => values.All(float.IsFinite);

    private static void ValidateSymbolCycles(IReadOnlyDictionary<ushort, SicSymbol> symbols, List<string> errors)
    {
        Dictionary<ushort, VisitState> states = new();
        Dictionary<ushort, int> longestCallChains = new();
        HashSet<ushort> reportedCycles = new();
        foreach (ushort root in symbols.Keys)
        {
            if (states.GetValueOrDefault(root) == VisitState.Complete) continue;

            Stack<SymbolTraversalFrame> stack = new();
            states[root] = VisitState.Active;
            stack.Push(CreateFrame(root, symbols[root]));

            while (stack.Count != 0)
            {
                SymbolTraversalFrame frame = stack.Peek();
                if (!frame.TryTakeNext(out ushort referencedId))
                {
                    longestCallChains[frame.SymbolId] = frame.LongestCallChain;
                    if (frame.LongestCallChain > SicConstants.MaximumSymbolDepth)
                        errors.Add($"Symbol call chain from symbol {frame.SymbolId} exceeds the depth limit.");
                    states[frame.SymbolId] = VisitState.Complete;
                    stack.Pop();
                    if (stack.Count != 0) stack.Peek().IncludeChild(frame.LongestCallChain);
                    continue;
                }
                if (!symbols.TryGetValue(referencedId, out SicSymbol? referenced)) continue;

                VisitState state = states.GetValueOrDefault(referencedId);
                if (state == VisitState.Active)
                {
                    if (reportedCycles.Add(referencedId))
                        errors.Add($"Circular symbol reference detected at symbol {referencedId}.");
                    continue;
                }
                if (state == VisitState.Complete)
                {
                    frame.IncludeChild(longestCallChains[referencedId]);
                    continue;
                }

                states[referencedId] = VisitState.Active;
                stack.Push(CreateFrame(referencedId, referenced));
            }
        }
    }

    private static SymbolTraversalFrame CreateFrame(ushort id, SicSymbol symbol) =>
        new(id, symbol.Instructions.Select(instruction => instruction.Payload)
            .Select(payload => payload switch
            {
                DrawSymbolPayload draw => (ushort?)draw.SymbolId,
                _ => null
            }).Where(symbolId => symbolId.HasValue).Select(symbolId => symbolId!.Value).ToArray());

    private enum VisitState { Unvisited, Active, Complete }

    private sealed class SymbolTraversalFrame(ushort symbolId, IReadOnlyList<ushort> references)
    {
        private int _index;
        public ushort SymbolId { get; } = symbolId;
        public int LongestCallChain { get; private set; } = 1;

        public void IncludeChild(int childCallChain) =>
            LongestCallChain = Math.Max(LongestCallChain, childCallChain + 1);

        public bool TryTakeNext(out ushort symbolId)
        {
            if (_index >= references.Count) { symbolId = default; return false; }
            symbolId = references[_index++];
            return true;
        }
    }
}

namespace SIC.Core.FSharp

open System
open System.Collections.Generic
open SIC.Contracts.Models

/// Creates a detached, canonical public contract through the semantic IR boundary.
[<AbstractClass; Sealed>]
type SemanticProgramNormalizer private () =
    static member private NormalizeInstructions(instructions: IReadOnlyList<SicInstruction>) =
        instructions
        |> Seq.map (fun instruction ->
            match SemanticContractMapper.TryFromContract(instruction) with
            | Some semantic -> SemanticContractMapper.ToContract(semantic)
            | None -> instruction)
        |> Array.ofSeq

    static member Normalize(program: SicProgram) : SicProgram =
        ArgumentNullException.ThrowIfNull program

        let instructions = SemanticProgramNormalizer.NormalizeInstructions(program.Instructions)
        let symbols =
            program.SymbolTable
            |> Seq.map (fun pair ->
                let symbol = pair.Value
                let normalizedInstructions =
                    SemanticProgramNormalizer.NormalizeInstructions(symbol.Instructions)
                let normalized =
                    SicSymbol(
                        symbol.Id, symbol.BoundsX, symbol.BoundsY,
                        symbol.BoundsWidth, symbol.BoundsHeight, normalizedInstructions)
                KeyValuePair(pair.Key, normalized))
            |> fun entries -> Dictionary<uint16, SicSymbol>(entries)
        let patterns =
            program.PatternTable
            |> Seq.map (fun pair ->
                let pattern = pair.Value
                let normalizedInstructions =
                    SemanticProgramNormalizer.NormalizeInstructions(pattern.Instructions)
                let normalized =
                    SicPattern(pattern.Id, pattern.TileWidth, pattern.TileHeight, normalizedInstructions)
                KeyValuePair(pair.Key, normalized))
            |> fun entries -> Dictionary<uint16, SicPattern>(entries)
        let palette = program.ColorPalette |> Array.ofSeq

        SicProgram(program.Header, instructions, program.MetadataJson, symbols, palette, patterns)

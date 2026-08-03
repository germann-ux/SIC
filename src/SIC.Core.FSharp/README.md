# SIC.Core.FSharp

Internal semantic core for SIC Exact Core v0.1.

The public interoperability contract remains in `SIC.Contracts`. This assembly owns the richer F# representation and must not expose its discriminated union as the general API of the solution.

## Boundaries

- `Domain/` defines the typed semantic instruction union and pure semantic queries.
- `IR/` contains the explicit, deterministic mapping to and from the public C# contracts.
- `Services/` exposes narrow services consumed by operational C# projects.

`SemanticProgramNormalizer` currently performs a lossless round trip through the semantic IR and detaches mutable instruction payloads and resource collections. Invalid opcode/payload combinations are intentionally preserved so that `SIC.Validation` remains responsible for producing public validation errors rather than normalization throwing early.

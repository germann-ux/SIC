# SIC.Core.FSharp

Internal semantic core for SIC Exact Core v0.1.

The public interoperability contract remains in `SIC.Contracts`. This assembly owns the richer F# representation and must not expose its discriminated union as the general API of the solution.

## Boundaries

- `Domain/` defines the typed semantic instruction union and pure semantic queries.
- `IR/` contains the explicit, deterministic mapping to and from the public C# contracts.
- `Services/` exposes narrow services consumed by operational C# projects.

The discriminated union and its mapper are internal assembly details. `SemanticProgramNormalizer` is the narrow C#-compatible service exposed to operational projects: it performs a lossless round trip through the semantic IR and detaches mutable instruction payloads and resource collections. Invalid opcode/payload combinations are intentionally kept outside the semantic IR and preserved for `SIC.Validation`, rather than being disguised as valid domain values or causing normalization to throw early.

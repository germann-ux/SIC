# SIC.Compiler

Compilador exacto y acotado de raster canónico RGBA8 a SIC. `SicRasterCompiler` ejecuta passes de síntesis observables; `SicPngCompiler` es un frontend compatible que decodifica PNG no entrelazado de 8 bits en gris, RGB o RGBA.

La síntesis genera varios candidatos —rectángulos fusionados verticalmente sobre un fondo dominante, gradiente lineal exacto y patrón periódico—, renderiza cada uno para comprobar igualdad RGBA y selecciona el menor tamaño serializado. Los reportes incluyen aplicabilidad, estimación opcional, tamaño real, tiempo, verificación y descarte. Puede rechazar SIC cuando el mejor candidato no reduce la fuente.

## Pipeline de candidatos

La orquestación está separada de los algoritmos concretos mediante los contratos de `Pipeline/`:

- `ISicCandidateSource` puede producir cero, uno o varios programas candidatos completos desde un `SicSynthesisContext` inmutable;
- `SicCompilationLimits` impone un máximo determinista de candidatos y el contexto propaga cancelación operativa sin convertir el tiempo de pared en semántica de búsqueda;
- `ISicCandidateEvaluator` materializa y verifica cada propuesta; el evaluator por defecto conserva la frontera Exact Core mediante serialización, recarga, validación, render y métricas RGBA8;
- `ISicCandidateSelectionPolicy` decide exclusivamente entre evaluaciones materializadas; la política estable solo admite candidatos exactos y escoge el menor;
- `ISicSynthesisPass` continúa soportado mediante un adaptador, por lo que los passes y consumidores existentes no cambian.

Esta reforma es infraestructura neutral: no añade regiones, funciones, búsqueda aproximada, recursos, chunks ni opcodes. Una síntesis experimental futura puede realizar esas etapas dentro de una fuente aislada y entregar propuestas completas al mismo límite de verificación, sin modificar el compilador Exact Core ni introducir semántica experimental en el formato estable.

# Levantamiento del estado actual de SIC

**Fecha de corte:** 2026-08-09. **Naturaleza:** inventario de archivos reales; no prescribe cambios ejecutables.

## 1. Decisiones y especificaciones existentes

ADR-0001 mantuvo Functional como laboratorio sin perfil serial, prohibió dependencias desde proyectos estables y congeló los bytes `SIC0`. También bosquejó `SIF0`, `FUNC` y `APPLY_FUNC`, pero declaró ese layout no normativo. ADR-0002 permitió `Vec2/StrokeCurve` solo en laboratorio. Ambas fueron reemplazadas por ADR-0003.

`Docs/V0.1/SIC_Exact_Core_v0.1.md` es el resumen normativo más cercano a lo implementado. Fija header `SIC0` de 24 bytes, chunks `META/PLTE/SYMB/PATT/CODE`, CRC32, instrucciones exactas, muestreo al centro, composición RGBA8 y round-trip exacto. Los demás documentos V0.1 contienen una ISA y formato más amplios o borradores; por ello no deben confundirse automáticamente con capacidades implementadas.

## 2. Arquitectura física observada

| Área | Proyecto/archivos | Responsabilidad y dependencias observadas |
|---|---|---|
| Contrato Exact Core | `src/SIC.Contracts` | Header, programa, instrucciones, payloads, recursos y resultados; no depende de otros proyectos SIC. |
| Semántica interna | `src/SIC.Core.FSharp` | DU/reglas/normalización; referencia Contracts. |
| Formato | `src/SIC.Format/SicBinaryLoader.cs`, `SicBinarySerializer.cs`, `SicCrc32.cs` | Lee/escribe SIC0 y referencia Contracts. |
| Validación | `src/SIC.Validation/SicProgramValidator.cs` | Reglas estructurales/semánticas sobre Contracts. |
| Renderer | `src/SIC.Rendering/SicRenderer.cs` | Ejecuta primitivas y composición sobre `SicImage`; referencia Contracts. |
| Runtime | `src/SIC.Runtime/SicExecutionPipeline.cs`, `SicProgramNormalizer.cs` | Normaliza, valida y renderiza; referencia Core F#, Rendering, Validation y Contracts. |
| Compilador | `src/SIC.Compiler/SicRasterCompiler.cs`, `Pipeline/*` | Candidatos de passes, serialización, carga, render y comparación exacta; referencia Format, Rendering, Validation y Contracts. |
| Selector | `src/SIC.Selection/*` | Analiza raster y arbitra SIC/PNG/WebP; referencia Compiler y Contracts. |
| CLI/benchmark | `src/SIC.Cli`, `src/SIC.Benchmarking` | Orquestación y medición; dependen de capas anteriores. |
| Contrato funcional | `src/SIC.Functional.Contracts` | Nodos/opcodes, expresiones, regiones/aplicaciones, perfiles, candidatos y métricas del prototipo. |
| Núcleo funcional | `src/SIC.Functional.Core.FSharp` | Mapeo, compilación, canonicalización, validador y evaluator del DAG. |
| Raster funcional | `src/SIC.Functional.Rendering` | Máscaras/curvas, cobertura y estimación de trabajo. |
| Síntesis funcional | `src/SIC.Functional.Synthesis` | Extracción, familias (círculo, rectángulo, segmento, línea, cuadrática), fitting, composición, cuantización y Pareto. |
| Benchmark funcional | `src/SIC.Functional.Benchmarking`, `benchmarks/SIC.Functional.BenchmarkRunner` | Corpus/mediciones; el tamaño funcional sigue siendo estimado. |

Los `.csproj/.fsproj` confirman dos subgrafos: el estable y el laboratorio funcional. Las pruebas `tests/SIC.Functional.Integration.Tests/ArchitectureTests.cs` vigilan precisamente la ausencia de referencias desde estable a Functional. Esto es evidencia del congelamiento que deberá cambiar, no una regla futura.

## 3. Flujo implementado

El flujo estable es: PNG admitido → RGBA8 → passes `ISicSynthesisPass`/adaptador de candidatos → `SicProgram` → serializer SIC0 → loader → validación/render → igualdad RGBA8 → costo por bytes. Runtime separa normalización, validación y render. Selector compara el SIC compilado con baselines externos.

El flujo funcional es paralelo: snapshot RGBA8 → extracción de región/contorno → familias → cuantización/compilación de expresión → raster funcional → calidad/costo/Pareto. `FunctionalCandidate` no es un artefacto del formato estable; no existe parser/serializer/runtime serial funcional. Por tanto, sus bytes estimados no pueden competir honestamente con SIC0.

## 4. Activos conservables

- La disciplina defensiva de chunks, CRC, longitudes, reserved-zero y límites de SIC0.
- Las primitivas, recursos de paleta/símbolo/patrón, estado, clipping y semántica Exact Core, encapsulados como una familia.
- Separación load/materialize/validate/execute y las pruebas golden/invalidas.
- La entrada canónica RGBA8, verificación por render y medición del artefacto real del compilador.
- Del laboratorio: DAG acíclico tipado, forma canónica, análisis de trabajo, cuantización previa a medir, operaciones escalares/Vec2 y composición booleana, sujetos a la nueva especificación.

## 5. Supuestos dependientes del congelamiento y contradicciones

| Supuesto actual | Evidencia | Contradicción con ADR-0003 |
|---|---|---|
| `SIC0` es el contrato inmutable | ADR-0001, README y antiguo encabezado Exact Core | Debe ser una familia heredada, no el contenedor futuro. |
| Ningún estable depende de Functional | ADR-0001 y ArchitectureTests | El sistema final necesita contratos, formato, validación y ejecución comunes. |
| Functional tiene formato/perfil separado | propuesta `SIF0/FUNC` y planes | Se exige un solo contenedor y una sola composición. |
| Aplicación funcional equivale a máscara/curva con color lateral | contratos/raster prototipo | El futuro incluye salidas Geometry/Mask/Color/Alpha y composición híbrida. |
| Tamaño funcional estimado basta para Pareto | `FunctionalMetrics` y benchmark | Solo bytes serializados pueden competir. |
| Exactitud es única política admitida | evaluador exacto actual | Debe coexistir `bounded-lossy` explícito y verificable. |
| Secuencia Exact Core es toda la escena | `SicProgram`/renderer | `SIC1` usa aplicaciones comunes que pueden referir varias familias. |

## 6. Propuestas y planes existentes

`Plans/Actual/SIC_Sistema_de_Síntesis_y_Composición_Funcional_v0.1.md`, su viabilidad y diagnóstico definieron gates y un laboratorio. `SIC_Subsistema_Funcional_v1_0_plan_fisico_implementable.md` describe mejoras físicas, pero su fase serial separada y su “decisión vigente” quedan reemplazadas. Se conservan como investigación histórica, no como plan activo.

## 7. Conclusión

No debe borrarse código en esta fase. La implementación posterior deberá converger los contratos y reemplazar la frontera artificial sin insertar un adaptador provisional. Exact Core y Functional aportan capacidades, pero ninguno de sus modelos actuales, por sí solo, es el modelo general final.

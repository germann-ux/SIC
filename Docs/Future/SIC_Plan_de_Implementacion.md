# Plan de implementación de la arquitectura unificada

Este plan empieza **después** de la fase documental. Cada etapa es un corte que permanece en la arquitectura final; no crea adaptadores desechables ni pipelines funcionales paralelos.

## E0 — Congelar conformidad documental

- **Objetivo:** convertir estos documentos en baseline versionada.
- **Afecta:** `Docs/`, `Plans/README.md`, checks documentales.
- **Previas/contratos:** ADR-0003; todos los documentos Future.
- **Pruebas:** enlaces locales, términos normativos, búsqueda de ADR-0001 como vigente, revisión de layout.
- **Termina cuando:** índices resuelven, ADR antiguas dicen reemplazadas y no cambió ningún archivo ejecutable.
- **Riesgo:** contradicción entre Q formats/layout; resolver antes de E1.
- **No reabrir:** arquitectura única, SIC1 y separación de responsabilidades.

## E1 — Contrato común mínimo de escena

- **Objetivo:** implementar Canvas/Scene/Application/source refs/IDs/fidelity sin comportamiento.
- **Previstos:** `src/SIC.Contracts/`, `src/SIC.Core.FSharp/IR/`; pruebas `SIC.Contracts.Tests`.
- **Previas:** E0. **Implementa:** Arquitectura §§2–4 y DAG §4.
- **Pruebas:** construcción válida/inválida, inmutabilidad, IDs tipados, dependencias de proyectos.
- **Termina cuando:** una escena tradicional, funcional e híbrida se expresa con el mismo contrato sin referencia a renderer/formato.
- **Riesgo:** filtrar modelos del prototipo; migrar conceptos, no copiar APIs.
- **No reabrir:** Application como unidad global y no dos programas.

## E2 — Núcleo numérico y DAG normativo

- **Objetivo:** tipos Q, operaciones v1, canonicalización, compilación a modelo validable y cálculo de trabajo; aún sin raster.
- **Previstos:** `SIC.Contracts`, `SIC.Core.FSharp` (destino normativo); migración selectiva desde `SIC.Functional.Contracts/Core.FSharp`; tests Core/Contracts.
- **Previas:** E1. **Implementa:** DAG §§1–3,6–7; Seguridad §§4–6.
- **Pruebas:** golden por operación, property tests de canonicalización/idempotencia, tipos/aridad, ciclos, overflow, profundidad y work.
- **Termina cuando:** vectores del DAG producen valores Q idénticos en C#/F# de referencia y todo inválido se clasifica antes de evaluación.
- **Riesgo:** tablas sRGB/raíz; publicar vectores exhaustivos y checksum.
- **No reabrir:** sin floats host, sin control de flujo/división v1, input anterior.

## E3 — Contenedor SIC1 vertical: escena tradicional mínima

- **Objetivo:** header/directorio, CAPS/TRAD/APPL/FIDP, serializer/parser determinista y validación, usando una aplicación rect/solid.
- **Previstos:** `SIC.Format`, `SIC.Validation`, `SIC.Contracts`; tests Format/Validation/Integration.
- **Previas:** E1–E2. **Implementa:** Formato §§1–3,4–5; taxonomía de seguridad.
- **Pruebas:** golden bytes, round-trip idempotente, truncación por cada offset, CRC, overflow, orden/reserved, fuzz.
- **Termina cuando:** bytes SIC1 reales sobreviven round-trip, se validan y representan la escena; aún no compiten en selector.
- **Riesgo:** layout 128-byte APPL; fixtures revisados byte por byte.
- **No reabrir:** magic SIC1, directorio, canonical strictness.

## E4 — Ejecución única con Exact Core como familia

- **Objetivo:** ejecutar el corte SIC1 tradicional mediante ValidatedArtifact y raster normativo común.
- **Previstos:** `SIC.Runtime`, `SIC.Rendering`, `SIC.Validation`; luego migración incremental de primitivas/gradientes/símbolos/patrones desde SIC0.
- **Previas:** E3. **Implementa:** Arquitectura §§2,7–8; DAG §§5–6.
- **Pruebas:** goldens RGBA8, clipping/centros/bordes, Q color/alfa/source-over, rechazo de ejecución cruda, regresión SIC0 separada.
- **Termina cuando:** todas las capacidades útiles Exact Core listadas en Estado §4 están representadas como Traditional SIC1 y ningún renderer paralelo es necesario.
- **Riesgo:** semántica SIC0 float difiere; SIC0 conserva sus goldens, SIC1 usa nueva semántica.
- **No reabrir:** Exact Core es familia; compatibilidad raster no significa byte compatibility.

## E5 — Primer corte funcional serial real

- **Objetivo:** añadir PARM/EXPR y Geometry circle/ellipse/box + Mask + solid paint dentro del mismo APPL/runtime.
- **Previstos:** Format, Validation, Runtime, Rendering y código migrado de `SIC.Functional.*`; tests por las mismas capas.
- **Previas:** E2–E4. **Implementa:** DAG completo, Formato EXPR/PARM, presupuestos.
- **Pruebas:** bytes/goldens, nodos/reference/type/cycle adversariales, límites, runtimes diferenciales, exactitud de SDF/bordes.
- **Termina cuando:** un artefacto SIC1 funcional real pasa serialize→parse→validate→execute con hash/bytes medidos; no hay Functional.Format/Runtime.
- **Riesgo:** coste por muestra; el validador debe probar la cota antes de render.
- **No reabrir:** Functional no desciende a FILL_CIRCLE.

## E6 — Híbridos, curvas, raster, color y alfa

- **Objetivo:** implementar RAST, booleanos, segmentos/quadratic, StrokeGeometry, expresión Color/Alpha y aplicaciones que mezclan fuentes.
- **Previstos:** mismas capas comunes, más synthesis; tests Integration/Rendering/Security.
- **Previas:** E5. **Implementa:** Arquitectura §4; DAG operaciones/aplicación; Formato RAST/APPL.
- **Pruebas:** goldens de union/intersection/difference, masks, curva, raster nearest, color/alfa, clip y tres familias en una escena; límites/subdivisiones.
- **Termina cuando:** el ejemplo híbrido de Formato §7 se ejecuta bit-exacto en dos implementaciones de prueba.
- **Riesgo:** combinatoria; enumeración se limita en E7, runtime sigue lineal y acotado.
- **No reabrir:** un contenedor/lista/orden global.

## E7 — Generación y evaluación común de candidatos

- **Objetivo:** sustituir passes/adaptador legacy y Pareto funcional estimado por CandidateDraft→CandidateArtifact común.
- **Previstos:** `SIC.Compiler/Pipeline`, `SIC.Functional.Synthesis` (migrado como generadores), `SIC.Selection`, Benchmarking.
- **Previas:** E4–E6. **Implementa:** Arquitectura §5; Candidatos §§1–3.
- **Pruebas:** todo candidato hace round-trip; bytes medidos; exact/bounded-lossy positivo/negativo; dominancia, desempates SHA; ninguna preferencia por familia.
- **Termina cuando:** Traditional, Functional, Raster e Hybrid compiten en un reporte común y las estimaciones no pueden ocupar `artifactBytes`.
- **Riesgo:** explosión de búsqueda; budgets del generador y dedupe antes/después de serializar.
- **No reabrir:** tamaño real, fidelidad raster, orden total.

## E8 — Frontends, CLI, compatibilidad opcional y aceptación

- **Objetivo:** exponer SIC1, benchmark reproducible y decidir explícitamente si se incorpora import/export SIC0.
- **Previstos:** CLI, Compiler frontends, Benchmarking, docs V1, test inventory.
- **Previas:** E7. **Implementa:** flujo completo.
- **Pruebas:** corpus exact/lossy, determinismo Debug/Release/plataformas, fuzz y límites, benchmark memoria/work, regresión SIC0.
- **Termina cuando:** artefactos seleccionados reproducibles y conformidad publicada; cualquier compatibilidad SIC0 tiene pruebas o se documenta ausente.
- **Riesgo:** baselines externos; fijar encoder/version/hash.
- **No reabrir:** no usar importador SIC0 como arquitectura interna.

## Decisiones pendientes explícitas

| Decisión | Alternativas | Recomendación | Consecuencias | ¿Bloquea? |
|---|---|---|---|---|
| Tabla exhaustiva sRGB↔linear y checksums | IEC exacta precomputada / aproximación polinómica fija | Generar y aprobar tabla IEC antes de E2 | Tabla: más bytes/documentación, máxima interoperabilidad; polinomio: menor tabla, más riesgo | **Sí, E2/E4** |
| Operación ellipse SDF exacta | algoritmo entero iterativo acotado / aproximación conservadora versionada | algoritmo entero con iteraciones fijas y goldens | Exacto cuesta más; aproximado exige error geométrico declarado | **Sí, E5** |
| Lectura/escritura SIC0 en producto final | import-only / import+export / ninguna | import-only tras E7 si corpus lo justifica | Coste de mantenimiento creciente; ninguna afecta SIC1 | No para E1–E7 |
| Límites operativos por dispositivo | único perfil / perfiles Low-Medium-High | perfiles declarados bajo máximos normativos | Mejora portabilidad pero añade negociación | No; default conservador basta |
| Compresión de RAST | ninguna v1 / codec obligatorio | ninguna v1 | Artefactos mayores; evita dependencia y nondeterminismo | No; cerrada para v1, revisar en minor |

No hay otras decisiones arquitectónicas silenciosas: cualquier operación nueva o blend adicional usa el proceso de extensión y no bloquea v1.

## Matriz de trazabilidad

| ADR-0003 | Especificación | Componentes | Etapas | Aceptación |
|---|---|---|---|---|
| D1 retirar freeze/SIC0 heredado | Estado §§1,5; Formato §6 | Docs, Format | E0,E4,E8 | ADR vieja reemplazada; regresión SIC0 aislada |
| D2 Exact Core familia | Arquitectura §§3–4 | Contracts/Rendering | E1,E4 | primitives SIC1 en APPL común |
| D3 Functional primera clase | DAG §§1–4 | Contracts/Core/Validation | E2,E5 | artefacto EXPR real y golden |
| D4 modelo/híbrido común | Arquitectura §§4–5; Formato APPL | todas las capas | E1,E6 | escena de tres familias, un orden |
| D5 cambios permitidos/no compat automática | Formato §§1,6 | Format/CLI | E3,E8 | SIC1 separado; política SIC0 explícita |
| D6 bytes/fidelidad/coste reales | Candidatos §§1–3 | Compiler/Selection | E7 | round-trip obligatorio y tamaño real |
| D7 exact/bounded-lossy neutral | Candidatos §§2–3; FIDP | Selection/Validation | E3,E7 | umbrales negativos/positivos y desempate |
| D8 sin provisional/doble pipeline | Arquitectura §§2–3 | solución completa | E1–E8 | grafo de dependencias y ausencia de Format/Runtime paralelo |
| Seguridad/determinismo | DAG §§5–7; Seguridad §§4–8 | Validation/Runtime | E2–E6 | fuzz, budgets, cross-runtime goldens |

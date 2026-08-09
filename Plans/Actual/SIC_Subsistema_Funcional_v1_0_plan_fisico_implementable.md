> **PLAN HISTÓRICO REEMPLAZADO (2026-08-09):** ADR-0003 reemplazó la “decisión vigente” indicada abajo y prohíbe el perfil/runtime paralelo aquí propuesto. El plan ejecutable actual es [`Docs/Future/SIC_Plan_de_Implementacion.md`](../../Docs/Future/SIC_Plan_de_Implementacion.md).

# SIC - Subsistema Funcional v1.0: plan fisico implementable

**Estado:** plan de implementacion sobre el codigo actual  
**Fecha base:** 2026-08-04  
**Entrada normativa:** `SIC - Especificacion del Subsistema Funcional v1.0`  
**Codigo base observado:** SIC Exact Core v0.1 + laboratorio `SIC.Functional.*`  
**Decision vigente:** `Docs/Decisions/ADR-0001-functional-profile-disposition.md` mantiene Functional como experimental y sin perfil serial.

## 1. Proposito operativo

Este plan convierte la especificacion funcional v1.0 en una ruta fisica aplicable al repositorio actual, manteniendo su logica central:

- funciones cerradas, tipadas y finitas;
- validacion antes de cualquier ejecucion;
- parametros cuantizados antes de verificar;
- seleccion por costo, error, trabajo, complejidad y riesgo;
- separacion entre compilador, runtime/render y formato;
- rechazo explicito cuando una primitiva, PNG, WebP u otra representacion sea mejor.

La implementacion no debe declarar `FUNC`, CLI estable ni selector estable hasta demostrar valor con evidencia reproducible y bytes reales. El estado correcto mientras eso no exista es laboratorio experimental.

## 2. Estado fisico actual

El repositorio ya contiene las fronteras principales:

| Responsabilidad | Proyecto/archivo actual | Estado |
|---|---|---|
| Contratos funcionales C# | `src/SIC.Functional.Contracts/` | Existe: expresiones, nodos, bounds, regiones, aplicaciones, perfiles y resultados basicos. |
| Semantica F# | `src/SIC.Functional.Core.FSharp/` | Existe: DU interna, mapeo, compilador, forma canonica, evaluator y workspace. |
| Raster funcional | `src/SIC.Functional.Rendering/` | Existe: mascara escalar, curva `Vec2`, cobertura binaria y 4 submuestras. |
| Sintesis funcional | `src/SIC.Functional.Synthesis/` | Existe: extractor por alfa, familias iniciales, cuantizacion, coste, Pareto y compositor simple. |
| Benchmark funcional | `src/SIC.Functional.Benchmarking/` y `benchmarks/SIC.Functional.BenchmarkRunner/` | Existe: runner nativo con baselines SIC/PNG/WebP verificados cuando las herramientas estan disponibles. |
| Pruebas | `tests/SIC.Functional.*.Tests/` | Existen 40 tests funcionales dentro de una suite total de 77 tests. |
| Formato/runtime funcional serial | `src/SIC.Functional.Format`, `Validation`, `Runtime` | No existen y no deben crearse antes de reabrir Gate 5. |

Verificacion local ejecutada como linea base:

```powershell
dotnet test SIC.sln -c Release --no-restore
```

Resultado observado: 77/77 tests pasan, 0 omitidos.

## 3. Brechas frente a la especificacion v1.0

Estas brechas definen el backlog real.

1. **Fitting incompleto.** Las familias actuales derivan muchos parametros desde el bounding box, no desde un ajuste robusto sobre mascara/contorno. `QuadraticCurveFamily` y `LineFamily` no prueban aun el criterio normativo de ajuste parametricamente fiel.
2. **Coste incompleto.** `FunctionalCandidateMetrics` mide bytes estimados, error y render work, pero todavia no modela de forma completa `CompileWork`, complejidad estructural `C(c)` ni riesgo numerico `N(c)` como componentes crudos de seleccion.
3. **Vec2/curvas parcial.** El enum y evaluator soportan `MakeVec2` y `RasterizeCurve`, pero la sintesis principal sigue usando `RasterizeMask`; las curvas parametricas no forman parte del pipeline de candidatos.
4. **Campos de color fuera.** El extractor toma una region alfa y aplica el color del primer pixel cubierto. Esto sirve para mascaras monocolor, pero no implementa campos escalares/color, gradientes funcionales ni variacion cromatica.
5. **Composicion limitada.** Existe `FunctionalExpressionComposer`, pero el motor no enumera automaticamente uniones/intersecciones/diferencias dentro de una misma region ni hace analisis residual progresivo.
6. **Comparacion final aun estimada.** El benchmark funcional distingue baselines serializados de `FunctionalEstimatedBytes`; no hay artefacto funcional real ni round-trip.
7. **Evidencia insuficiente para conformidad.** La suite es verde, pero faltan fuzz amplio, goldens versionados por politica de raster, matriz Debug/Release/OS, memoria/throughput y corpus real/ciego.

## 4. Invariantes de implementacion

Estas reglas bloquean atajos que romperian la logica normativa:

- Ningun proyecto estable (`SIC.Contracts`, `SIC.Format`, `SIC.Validation`, `SIC.Runtime`, `SIC.Rendering`, `SIC.Compiler`, `SIC.Selection`, `SIC.Cli`) debe depender de `SIC.Functional.*` antes de una ADR sucesora.
- Ninguna expresion cruda se rasteriza: todo camino debe pasar por `FunctionalExpressionCompiler.Compile` y recibir un `CompiledFunctionalExpression`.
- La medicion final usa `QuantizedExpression`, nunca parametros internos de mayor precision.
- `EstimatedBytes` no se presenta como `SerializedBytes`.
- Los limites se verifican por conteos deterministas; el reloj solo actua como watchdog externo.
- `BoundedLossy` no compite como si fuera lossless.
- Una funcion solo gana si domina o supera el costo total contra alternativas comparables.

## 5. Arquitectura fisica objetivo inmediata

No se requiere crear una arquitectura nueva; se debe completar la existente.

```text
SicImage RGBA8
  -> FunctionalRasterSnapshot.CopyFrom
  -> FunctionalRegionExtractor / FunctionalContourExtractor
  -> IFunctionalFamily.Fit
  -> FunctionalQuantizer
  -> FunctionalExpressionCompiler.Compile
  -> FunctionalRasterizer
  -> FunctionalQualityEvaluator
  -> FunctionalCostEvaluator / FunctionalParetoFrontier
  -> FunctionalSynthesisResult
  -> FunctionalBenchmarkRunner
```

La frontera serial futura, si se autoriza, debe quedar separada:

```text
src/SIC.Functional.Format/
src/SIC.Functional.Validation/
src/SIC.Functional.Runtime/
tests/SIC.Functional.Format.Tests/
tests/SIC.Functional.Validation.Tests/
tests/SIC.Functional.Runtime.Tests/
```

No se integra en `SIC0` ni en el renderer estable como extension silenciosa.

## 6. Fase 0 - Congelar evidencia actual

**Objetivo:** dejar un punto de partida reproducible.

Cambios fisicos:

- Ejecutar `eng/run-functional-readiness.ps1` bajo `benchmarks/results/<fecha>_<commit>_functional_readiness/`; esta carpeta es evidencia local regenerable y no se versiona. Publicar únicamente sus conclusiones durables bajo `benchmarks/reports/functional/<fecha>-<commit>-gate/`.
- Confirmar que el inventario `tests/test-inventory.md` coincide con discovery real.
- Documentar en el reporte si `cwebp`/`dwebp` estan disponibles; si no, marcar WebP como baseline ausente, no como cero.
- Anotar el SHA completo del commit, SDK, runtime, SO y arquitectura.

Gate:

- Restore locked, build Debug/Release, test Debug/Release y benchmark smoke ejecutados.
- 77 tests descubiertos o inventario actualizado por decision explicita.
- Ninguna dependencia inversa desde proyectos estables a `SIC.Functional.*`.

## 7. Fase 1 - Cierre semantico del lenguaje funcional

**Objetivo:** que la gramatica cerrada y tipada sea una propiedad probada, no una convencion.

Cambios fisicos:

- En `src/SIC.Functional.Contracts/Results/FunctionalMetrics.cs`, separar metricas en:
  - `FunctionalCompileWork`;
  - `FunctionalRenderWork`;
  - `FunctionalComplexityVector`;
  - `FunctionalNumericalRisk`.
- En `src/SIC.Functional.Core.FSharp/Services/FunctionalExpressionCompiler.fs`, consolidar errores estructurados para:
  - opcode no soportado;
  - aridad;
  - tipo de salida;
  - tipos de input;
  - referencias futuras;
  - root incompatible;
  - nodos inalcanzables;
  - profundidad;
  - parametros e inmediatos no finitos;
  - presupuesto estatico.
- Decidir formalmente si `Vec2` entra en el MVP de sintesis o queda solo como runtime experimental. Si entra, permitir nodos `Vec2` unicamente donde la semantica lo exige; si no entra, deshabilitarlo del perfil de sintesis.
- En `CompiledFunctionalExpression`, exponer solo datos de auditoria necesarios: nodos, profundidad, bounds, forma canonica y trabajo maximo; nunca almacenamiento mutable ni DU.
- Normalizar `-0`, subnormales y overflow intermedio con reglas probadas.

Pruebas:

- Ampliar `tests/SIC.Functional.Core.Tests/Vec2AndFuzzTests.cs` y `FunctionalCompilerTests.cs`.
- Agregar tabla exhaustiva por opcode: aridad correcta, aridad menor/mayor, tipos validos/invalidos, indices futuro/fuera, no finitos y profundidad limite.
- Probar que todo contrato rechazado produce codigo estable y no crea handle compilado.
- Probar que toda expresion aceptada termina con valores finitos.

Gate:

- Cero paths de raster/synthesis aceptan `FunctionalExpression` cruda.
- Forma canonica idempotente e independiente de cultura.
- Work estatico calculado antes de evaluar y mayor o igual al dinamico en todos los tests.

## 8. Fase 2 - Rasterizacion normativa de laboratorio

**Objetivo:** fijar una semantica de raster reproducible para mascaras y curvas.

Cambios fisicos:

- En `src/SIC.Functional.Rendering/FunctionalRasterizer.cs`, separar:
  - `RasterizeMask`;
  - `RasterizeCurve`;
  - calculo de work estatico;
  - mezcla `source-over`;
  - conversion de cobertura a alfa.
- Reemplazar calculos dispersos de work por un helper probado que use `checked` o rechazo explicito.
- Definir como politicas permitidas:
  - `BinaryPixelCenter`;
  - `FixedFourSamples`.
- Fijar bordes inclusivos: mascara acepta `value <= 0`.
- Fijar curva: `t = i / subdivisions`, extremos incluidos, grosor en pixeles SIC, distancia a polilinea determinista.

Pruebas:

- Goldens RGBA8 en `tests/SIC.Functional.Rendering.Tests/` para circulo, rectangulo, segmento, union, interseccion, diferencia y bounds dentro/fuera/parcial.
- Goldens para `RasterizeCurve` con linea horizontal, diagonal, curva degenerada y stroke widths limite.
- Prueba diferencial simple en tests contra una implementacion de referencia deliberadamente lenta.
- Tests de asignacion/memoria para evitar buffers por muestra.

Gate:

- Debug y Release producen el mismo SHA-256 RGBA8.
- Ninguna rasterizacion excede su cota dinamica.
- Cualquier resultado `NaN`/infinito falla de forma fatal y visible.

## 9. Fase 3 - Fitting real y familias candidatas

**Objetivo:** que la clasificacion y el ajuste respondan a la region, no solo a su caja.

Cambios fisicos:

- En `src/SIC.Functional.Synthesis/Fitting/`, introducir `FunctionalFitContext` con contorno, momentos, mascara y presupuesto de iteraciones.
- Reemplazar o ampliar `BoundedParameterOptimizer` para optimizar parametros cuantizados dentro del loop.
- `LineFamily`:
  - ajustar semiplanos horizontal, vertical y oblicuo desde puntos de borde;
  - evitar positivos donde el bounding box convierte todo en rectangulo.
- `QuadraticCurveFamily`:
  - ajustar conica/elipse/parabola desde mascara/contorno;
  - rechazar degeneradas con razon estable;
  - corregir el caso B del corpus o reclasificarlo explicitamente.
- `CircleSdfFamily`:
  - estimar centro/radio desde momentos o contorno;
  - validar radios enteros/fraccionarios y circulos desplazados.
- `RectangleSdfFamily`:
  - validar uniformidad rectangular frente a rectangulos Exact Core; rechazar cuando `FillRect` sea mejor.
- `SegmentSdfFamily`:
  - ajustar extremos y radio desde contorno;
  - probar diagonal y caso degenerado.
- En `FunctionalRegionExtractor`, agregar clasificacion de color:
  - monocolor exacto;
  - alfa variable;
  - color variable no soportado;
  - gradiente candidato futuro.

Pruebas:

- Positivos por familia en 16, 32, 64 y 256.
- Negativos: ruido, fotografia, textura, gradiente no soportado, primitivas SIC ya optimas.
- Cancelacion en cada bucle de fitting.
- Cuantizacion obligatoria antes de medir calidad final.

Gate:

- Tres familias genuinamente positivas en tres resoluciones.
- Linea oblicua aceptada por ajuste, no por clipping trivial.
- Controles negativos rechazados antes de busqueda profunda.

## 10. Fase 4 - Composicion funcional progresiva

**Objetivo:** implementar la logica normativa de composicion, residual y poda sin explosion combinatoria.

Cambios fisicos:

- En `FunctionalExpressionComposer`, completar union, interseccion y diferencia como operaciones canonicas sobre DAGs escalares.
- En `FunctionalSynthesisEngine`, enumerar composiciones dentro de una misma region cuando una familia simple no alcanza calidad.
- Agregar analisis residual:
  - rasterizar mejor candidato cuantizado;
  - calcular mascara residual;
  - generar subcandidatos;
  - conservar solo si `DeltaE / DeltaS > tau` y no viola presupuesto.
- En `FunctionalCandidatePruner`, deduplicar por hash canonico antes de rasterizar.
- Hacer explicito el orden alfa y la aplicacion por capa.

Pruebas:

- Caso perforado por diferencia.
- Union de dos circulos/segmentos.
- Interseccion con bounds solapados.
- Limites `maxDepth`, `maxCandidates`, `maxRegions`, `maxIterations` en `limite - 1`, `limite` y `limite + 1`.
- Reporte de razones de poda y descarte.

Gate:

- La composicion mejora a familias simples en mas de un caso/resolucion.
- Entradas adversariales no superan limites ni crecen sin cota.
- El frente de Pareto conserva metricas crudas y desempate estable.

## 11. Fase 5 - Modelo de seleccion J(c)

**Objetivo:** materializar el criterio normativo de costo sin ocultar componentes.

Cambios fisicos:

- Extender `FunctionalCostEvaluator` para calcular:
  - `S(c)`: bytes estimados por scope;
  - `E(c)`: `FunctionalErrorVector`;
  - `R(c)`: render work estatico/dinamico;
  - `C(c)`: nodos, profundidad, parametros, fan-out y composicion;
  - `N(c)`: no finitos evitados, parametros extremos, operaciones sensibles, degeneraciones.
- Introducir `FunctionalCostPolicy` con pesos versionados `lambda_s`, `lambda_e`, `lambda_r`, `lambda_c`, `lambda_n`.
- Aplicar primero restricciones duras, luego Pareto, luego score ponderado solo como desempate explicable.
- No comparar scopes distintos:
  - `RegionalPayload` solo diagnostico;
  - `SingleRegionFullCanvas` contra canvas completo equivalente;
  - `ComposedFullCanvas` para decisiones publicables.
- Comparar contra mejor SIC Exact, PNG y WebP lossless del mismo raster.

Pruebas:

- Dominancia de Pareto con empates estables.
- Score con componentes finitos y normalizados.
- `Exact` exige error cero en todos los componentes.
- `BoundedLossy` queda etiquetado y no se mezcla con lossless.

Gate:

- Cada candidato aceptado incluye desglose `S/E/R/C/N`.
- Ningun candidato funcional se declara ganador por bytes estimados frente a bytes reales.
- El reporte permite explicar por que gano o perdio.

## 12. Fase 6 - Benchmark y evidencia reproducible

**Objetivo:** producir evidencia suficiente para decidir si el subsistema debe avanzar.

Cambios fisicos:

- Completar `benchmarks/SIC.Functional.BenchmarkRunner/Program.cs` para persistir:
  - hashes fuente, funcional y baselines;
  - expresion canonica;
  - perfil completo;
  - limites;
  - razones de rechazo;
  - tiempos con warmup;
  - asignaciones;
  - MPix/s;
  - work compile/render.
- Ampliar `benchmarks/corpus/functional-a-j.manifest.json` con resoluciones mayores y metadatos de procedencia/licencia.
- Agregar corpus real/ciego separado para fotografia, textura, UI/texto, ruido y adversariales.
- Hacer que WebP sea obligatorio solo para runs de gate; en smoke puede quedar marcado como unavailable.
- Persistir resultados bajo:

```text
benchmarks/results/<fecha>_<commit>_functional_gate/  # local, regenerable
  environment.json
  corpus-manifest.json
  test-summary.json
  results.json
  results.csv
  report.md
  artifacts/

benchmarks/reports/functional/<fecha>-<commit>-gate/ # versionado
  README.md
  benchmark.md
  blind-proxies.md
  conformance.md
```

Gate:

- Repeticion del mismo commit produce mismos hashes funcionales y mismas decisiones.
- Al menos un caso funcional aporta valor frente al mejor baseline comparable.
- Casos negativos se rechazan con razon estable.
- El informe distingue `estimated` vs `serialized`.

## 13. Fase 7 - Conformidad de laboratorio

**Objetivo:** acercar el laboratorio a la lista normativa de conformidad sin crear formato.

Checklist:

- Gramatica cerrada y tipada.
- Ciclos y referencias invalidas rechazadas.
- Toda funcion validada antes de ejecutar.
- Presupuestos de compilacion/render controlados.
- Parametros cuantizados verificados.
- Resultados deterministas.
- Comparacion contra alternativas.
- Rechazo explicito.
- Separacion compilador/render.
- Sin ejecucion arbitraria.

Trabajo fisico:

- Crear un reporte de conformidad en `benchmarks/results/.../functional_conformance.md`.
- Vincular cada punto con tests, goldens, fuzz o benchmark.
- Marcar explicitamente lo que sigue como `no implementado`: campos de color, serializacion real, runtime funcional serial y selector estable.

Gate:

- Todos los puntos implementados tienen evidencia ejecutada.
- Los puntos no implementados estan bloqueados por ADR/Gate, no omitidos silenciosamente.

## 14. Fase 8 - Reapertura serial opcional

**Objetivo:** solo si Fases 0-7 pasan, convertir el laboratorio en un perfil interoperable separado.

Precondicion:

- Nueva ADR que cambie `mantener experimental` por `reducir` o `integrar`.
- Evidencia de valor repetible en `ComposedFullCanvas`.
- Layout binario cerrado y revisado.

Cambios fisicos autorizables despues de la ADR:

- Crear `SIC.Functional.Format` con parser/serializer para el perfil funcional separado.
- Crear `SIC.Functional.Validation` con validacion estructural, semantica y presupuestos antes de asignar/renderizar.
- Crear `SIC.Functional.Runtime` para cargar recursos ya validados y ejecutar aplicaciones funcionales.
- Agregar tests de golden bytes, truncados, duplicados, indices invalidos, ciclos, no finitos, overflow y chunks desconocidos.
- Crear adaptador opt-in de compilador experimental; no tocar `sic compile` por defecto.
- Integrar el selector solo con bytes reales y calidad comparable.

Gate:

- Round-trip canonico funcional real.
- Exact Core rechaza limpiamente el perfil funcional.
- El selector no usa estimaciones como decision final.

## 15. Orden recomendado de trabajo

1. Ejecutar y versionar readiness.
2. Cerrar semantica F#/contratos y ampliar fuzz de DAG.
3. Consolidar raster/goldens de mascara y curva.
4. Reescribir fitting para linea, cuadratica, circulo, rectangulo y segmento desde mascara/contorno.
5. Implementar composicion residual y diferencia perforada.
6. Implementar `S/E/R/C/N` y politica de seleccion.
7. Completar benchmark nativo con artefactos y corpus real/ciego.
8. Publicar reporte de conformidad de laboratorio.
9. Decidir Gate serial mediante ADR.

## 16. Definicion de terminado

El plan queda completado cuando existe evidencia versionada de que:

- la suite Exact Core y Functional pasa en Debug/Release;
- los goldens funcionales son estables;
- fuzz no encuentra ciclos, no finitos, overflow ni trabajo fuera de presupuesto;
- los candidatos aceptados usan parametros cuantizados;
- el benchmark compara scopes equivalentes;
- al menos una mejora funcional es repetible o el experimento se cierra honestamente;
- no existe `FUNC` ni runtime serial mientras los gates no lo autoricen.

El resultado valido puede ser `integrar`, `reducir`, `mantener experimental` o `abandonar`. La especificacion v1.0 exige seleccion por evidencia; por tanto, rechazar la emision funcional cuando no gana tambien es una implementacion correcta de la logica del subsistema.

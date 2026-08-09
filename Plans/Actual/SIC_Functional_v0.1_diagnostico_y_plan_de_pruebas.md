> **PLAN HISTÓRICO REEMPLAZADO (2026-08-09):** ADR-0003 retiró Gate 5 y la separación funcional. No es un plan vigente. El plan ejecutable actual es [`Docs/Future/SIC_Plan_de_Implementacion.md`](../../Docs/Future/SIC_Plan_de_Implementacion.md).

# SIC Functional v0.1 — diagnóstico y plan de verificación integral

**Estado:** plan activo de validación; bloquea cualquier reapertura de Gate 5  
**Fecha:** 2026-08-04  
**Ámbito:** todos los proyectos `SIC.Functional.*`, sus tests, el corpus A–J y la regresión de SIC Exact Core v0.1  
**Resultado esperado:** evidencia ejecutada, reproducible y versionada; no solo presencia de tests o resultados de un espejo semántico

## 1. Propósito

Este documento define el trabajo necesario para probar correctamente toda la implementación funcional añadida en las tandas 1–4. No autoriza formato serial, CLI ni integración con el selector. Su objetivo es convertir el laboratorio actual en evidencia auditable y decidir con datos si procede mantenerlo, reducirlo, corregirlo o reabrir Gate 5.

Una prueba se considera válida únicamente cuando:

1. ejecuta el ensamblado .NET/F# real que se pretende validar;
2. identifica commit, SDK, runtime, configuración, SO y arquitectura;
3. conserva inputs, configuración, hashes y resultados sin redondear;
4. distingue bytes estimados de bytes realmente serializados;
5. falla de forma visible ante una divergencia, un presupuesto excedido o un control negativo aceptado;
6. puede repetirse mediante un comando documentado en un checkout limpio.

## 2. Diagnóstico del estado actual

### 2.1 Evidencia disponible

- Existe separación física entre contratos, núcleo F#, rendering, synthesis y benchmarking.
- Existen proyectos xUnit para contratos, core, rendering, synthesis, benchmarking e integración.
- Hay tests escritos para validación topológica, tipos, no finitos, canonicalización, cuantización, SDF, curvas, bounds, composición, presupuestos y límites.
- El harness Python `run_functional_reference_benchmarks.py` ejecuta un espejo semántico determinista del corpus A–J a 16², 32² y 64².
- Los baselines de dicho harness son bytes serializados para SIC Exact de rectángulos, PNG y WebP lossless; el tamaño funcional sigue siendo estimado.
- La ejecución de referencia del 2026-08-04 aceptó exactamente 9 de 30 casos, no obtuvo ninguna victoria frente al mejor baseline y no superó Gate 3.

### 2.2 Evidencia que falta

- No hay una ejecución versionada de `dotnet restore`, `dotnet build` ni `dotnet test` sobre la rama funcional completa.
- No se ha demostrado que todos los nuevos proyectos compilen en Debug y Release.
- No existe matriz ejecutada en más de un SO/arquitectura ni comparación byte a byte Debug/Release.
- El benchmark nativo `SIC.Functional.Benchmarking` no dispone de una entrada ejecutable que recorra todo el corpus y persista un reporte completo.
- El runner funcional recibe tamaños de baseline suministrados por el llamador; todavía no construye ni verifica por sí mismo todos los artefactos comparados.
- No existen bytes funcionales reales, por lo que `EstimatedBytes` no puede usarse para superar Gate 3 ni Gate 5.
- El corpus H–J usa proxies sintéticos. Falta un corpus versionado de fotografías, texturas y entradas adversariales reales con licencia/procedencia.
- Los umbrales actuales de rendimiento no tienen una medición nativa de referencia que justifique su valor.
- No hay cobertura publicada, historial de flakes ni ejecución prolongada para detectar crecimiento de memoria.

### 2.3 Hallazgos funcionales que las pruebas deben tratar como bloqueantes

1. **Cuadrática:** el caso B del corpus de referencia no es reproducido exactamente por `quadratic-implicit-v1`; inferir coeficientes solo desde el bounding box no basta.
2. **Perforación:** el caso D no alcanza el compositor booleano porque el motor no enumera automáticamente una diferencia dentro de una misma región.
3. **Línea:** el éxito del caso E mediante `line-implicit-v1` se debe al clipping al bounding box, que convierte un semiplano en un relleno rectangular; no demuestra fitting de una recta oblicua.
4. **Composición adversarial:** G–J se rechazan por profundidad, pero falta demostrar que todos los contadores y motivos de descarte coinciden con el límite exacto esperado.
5. **Coste:** en los nueve casos exactos el funcional estimado pierde frente al mejor baseline. Antes de diseñar bytes debe demostrarse valor en un scope comparable.

## 3. Principios de la campaña

### 3.1 Tres niveles de oráculo

- **Oráculo semántico:** valores escalares/Vec2, máscara, RGBA8 y work units esperados.
- **Oráculo diferencial:** misma entrada evaluada por la ruta de referencia, cualquier ruta optimizada y el espejo Python; solo se permiten diferencias explícitamente documentadas.
- **Oráculo de artefacto:** bytes, round-trip y rechazo cruzado. Este nivel queda pendiente mientras no exista un perfil serial autorizado.

### 3.2 Separación de exactitud y rendimiento

Los tests de exactitud no medirán reloj. Los benchmarks de rendimiento solo se ejecutarán después de superar los tests semánticos y nunca podrán convertir una divergencia en un resultado aceptable.

### 3.3 Contadores antes que timeouts

Los límites de nodos, profundidad, parámetros, regiones, candidatos, iteraciones, composición, muestras y work units se comprobarán con valores exactos. El timeout será únicamente una defensa externa del proceso de test.

## 4. Fase 0 — entorno reproducible

### 4.1 Fijar toolchain

1. Añadir `global.json` con un SDK .NET 8 probado y una política explícita de roll-forward.
2. Documentar dependencias nativas del benchmark, incluida la versión de `libwebp`.
3. Añadir un script de bootstrap/check que no instale silenciosamente dependencias y falle indicando qué falta.
4. Registrar salida completa de:

```bash
dotnet --info
dotnet --list-sdks
python3 --version
git rev-parse HEAD
uname -a
```

### 4.2 Matriz mínima

| Entorno | Configuraciones | Obligatorio |
|---|---|:---:|
| Ubuntu x64 | Debug, Release | Sí |
| Windows x64 | Debug, Release | Sí antes de cerrar Gate 4 |
| Ubuntu arm64 o macOS arm64 | Release | Sí antes de proponer interoperabilidad |

Cada job debe partir de checkout limpio, restaurar desde lock file y subir TRX, logs, cobertura y resultados de benchmark como artifacts.

## 5. Fase 1 — compilar antes de interpretar resultados

Ejecutar, en este orden:

```bash
dotnet restore SIC.sln --locked-mode
dotnet build SIC.sln -c Debug --no-restore
dotnet build SIC.sln -c Release --no-restore
dotnet test SIC.sln -c Debug --no-build --logger "trx;LogFileName=debug.trx"
dotnet test SIC.sln -c Release --no-build --logger "trx;LogFileName=release.trx"
```

Trabajo previo necesario:

- crear y versionar `packages.lock.json` para todos los proyectos;
- activar análisis nullable y warnings coherentes con el repositorio;
- tratar como fallo cualquier error del compilador F#, referencia circular, API inaccesible o test que no se descubra;
- comparar el número de proyectos y tests descubiertos con un inventario versionado para evitar suites vacías.

**Criterio de salida:** cero errores en ambas configuraciones y todos los tests descubiertos. Un test omitido, no cargado o filtrado no cuenta como aprobado.

## 6. Fase 2 — regresión de Exact Core y frontera arquitectónica

Ejecutar primero los proyectos estables, sin tests funcionales:

```bash
dotnet test tests/SIC.Contracts.Tests/SIC.Contracts.Tests.csproj -c Release
dotnet test tests/SIC.Format.Tests/SIC.Format.Tests.csproj -c Release
dotnet test tests/SIC.Validation.Tests/SIC.Validation.Tests.csproj -c Release
dotnet test tests/SIC.Runtime.Tests/SIC.Runtime.Tests.csproj -c Release
dotnet test tests/SIC.Rendering.Tests/SIC.Rendering.Tests.csproj -c Release
dotnet test tests/SIC.Integration.Tests/SIC.Integration.Tests.csproj -c Release
```

Después ejecutar `SIC.Functional.Integration.Tests` y comprobar:

- cada ensamblado estable se carga explícitamente;
- ninguno referencia `SIC.Functional.*`;
- ninguna API pública funcional expone DU, `FSharpOption`, `FSharpResult`, listas F# ni funciones curried;
- `CompiledFunctionalExpression` no tiene constructor público;
- CLI, selector, loader, serializer y runtime estables producen exactamente los mismos bytes/resultados que en el commit base.

**Criterio de salida:** 100 % de regresión estable y cero dependencias inversas.

## 7. Fase 3 — contratos y núcleo semántico F#

### 7.1 Tabla exhaustiva de opcodes

Crear una teoría por cada opcode con:

- aridad correcta, una menor y una mayor;
- tipos de cada input y output;
- índices cero, máximo válido, futuro y fuera de rango;
- payload normal, `-0`, subnormal, máximos finitos, NaN e infinitos;
- profundidad exactamente en el límite y una unidad por encima;
- work estático esperado.

La tabla debe comprobar `Constant`, `InputX/Y/T`, `Parameter`, suma, resta, multiplicación, min/max, absoluto, `MakeVec2`, círculo, rectángulo y segmento.

### 7.2 Topología y clausura

- DAG mínimo y máximo.
- Root que no sea el último nodo.
- Nodos inalcanzables rechazados con código estable.
- Ciclos representados como referencias futuras y fan-out máximo.
- Un nodo muerto que produciría overflow nunca debe ejecutarse ni inflar una expresión aceptada.

### 7.3 Workspace y evaluator

- Reutilizar un workspace en millones de muestras sin asignación proporcional.
- Rechazar un workspace perteneciente a otro handle.
- Definir y probar que el workspace no es thread-safe, o implementar aislamiento por llamada.
- Comparar `Evaluate`, `EvaluateValue` y `EvaluateVec2` para la misma semántica.
- Probar overflow intermedio, segmento degenerado, cero con signo y subnormales.

### 7.4 Canonicalización

- Idempotencia y cultura independiente.
- Bounds incluidos en la identidad.
- Equivalencia conmutativa solo para operaciones declaradas conmutativas.
- Diferencia entre resta/diferencia con operandos invertidos.
- Parámetros, aplicación, cobertura y orden regional incluidos en el hash que corresponda.

**Criterio de salida:** todo contrato aceptado termina con valor finito y todo contrato rechazado devuelve el mismo error estructurado en ejecuciones repetidas.

## 8. Fase 4 — rasterización y trabajo

### 8.1 Goldens RGBA8

Versionar máscaras y hashes para:

- círculo, rectángulo y segmento;
- semiplanos horizontal, vertical y oblicuo;
- cuadráticas elíptica, parabólica y degenerada;
- unión, intersección y diferencia;
- bounds dentro, fuera y parcialmente solapados;
- alfa 0, 1, 127, 128, 254 y 255;
- cobertura binaria y cuatro submuestras;
- curvas abiertas, cerradas, degeneradas y tangentes al borde.

Cada golden se ejecutará al menos en 8², 32² y 256². Debug y Release deben producir el mismo SHA-256 RGBA8.

### 8.2 Presupuestos y asignaciones

- Verificar `staticUnits >= dynamicDelta` en cada caso.
- Reutilizar el mismo contador en renders sucesivos y comparar solo el delta.
- Rechazar trabajo excesivo antes de reservar `SicImage`, puntos de curva o buffers grandes.
- Medir asignaciones para 128², 1024² y 4096²; el crecimiento permitido debe corresponder al framebuffer, no al número de muestras.
- Ejecutar una prueba de estrés repetida y comprobar que memoria retenida no crece entre lotes.

### 8.3 Prueba diferencial

Implementar un rasterizador de referencia deliberadamente simple en tests. Compararlo byte a byte con la ruta normal para miles de expresiones válidas generadas con seed fija.

**Criterio de salida:** cero divergencias RGBA8, cero subestimaciones de trabajo y ninguna asignación por píxel/nodo en la ruta reutilizable.

## 9. Fase 5 — synthesis, fitting y composición

### 9.1 Sustituir positivos engañosos

El dataset de línea debe incluir líneas oblicuas y semiplanos cuyo bounding box no pueda convertir el resultado en un rectángulo trivial. El test solo pasa si los coeficientes ajustados reproducen la máscara, no por clipping.

### 9.2 Reparar y probar familias

Para cada familia, usar 3 resoluciones y variaciones trasladadas/no centradas:

| Familia | Positivos obligatorios | Negativos obligatorios |
|---|---|---|
| Línea implícita | horizontal, vertical, oblicua | rectángulo cerrado, ruido |
| Cuadrática | elipse, parábola, caso trasladado | degenerada, textura |
| Círculo SDF | radios enteros/fraccionarios | elipse no circular |
| Rectángulo SDF | tamaños pares/impares | forma perforada |
| Segmento SDF | horizontal, diagonal, degenerado | polilínea no representable |

La familia cuadrática no supera esta fase hasta reproducir el caso B o hasta que el corpus/documento deje explícitamente de declararlo positivo.

### 9.3 Optimizer y cuantización

- Demostrar que toda medición final usa la expresión cuantizada.
- Incluir `float.MaxValue`, `float.Epsilon`, pasos no representables y empates.
- Probar límite exacto de iteraciones y cancelación en cada punto del loop.
- Registrar intentos, podas y motivo final sin depender del reloj.

### 9.4 Composición

- Enumerar y verificar unión, intersección y diferencia dentro de una misma región.
- Hacer que D perforada llegue a `difference` con profundidad acotada.
- Probar orden `source-over` con colores/alfa distintos.
- Construir casos con 1, límite−1, límite y límite+1 candidatos/regiones.
- Comprobar deduplicación por hash antes de rasterizar y crecimiento máximo teórico/observado.

**Criterio de salida:** tres familias genuinamente positivas en tres resoluciones, composición útil en más de un caso y controles negativos rechazados por una razón específica.

## 10. Fase 6 — fuzzing y seguridad

Crear dos campañas separadas:

### 10.1 Fuzz estructural rápido, en cada PR

- 10 000 DAG con seed versionada;
- opcodes desconocidos, aridades, tipos, referencias y bounds inválidos;
- parámetros extremos y presupuestos diminutos;
- timeout por proceso solo como última defensa.

### 10.2 Fuzz prolongado, programado

- mínimo 1 000 000 de DAG/máscaras por campaña;
- varias seeds publicadas;
- RSS máximo y duración registrados;
- corpus de regresión minimizado para cada crash/divergencia;
- ejecución con detección de overflow y, cuando sea viable, sanitizers en dependencias nativas del benchmark.

Propiedades:

- ninguna excepción no documentada;
- ningún stack overflow ni recursión dependiente del input;
- ninguna asignación calculada desde input antes de validar límites;
- ninguna evaluación supera su cota estática;
- todo resultado aceptado es finito y reproducible.

## 11. Fase 7 — benchmark nativo correcto

### 11.1 Crear una entrada ejecutable

Añadir un ejecutable experimental separado, por ejemplo `benchmarks/SIC.Functional.BenchmarkRunner`, que referencie `SIC.Functional.Benchmarking` y acepte:

```text
--corpus <manifest>
--resolutions 16,32,64,256,1024
--profile exact|lossy
--seed <n>
--sic-baseline-dir <path>
--webp-baseline-dir <path>
--output <path>
```

No debe integrarse en `SIC.Cli` estable.

### 11.2 Baselines

- Generar SIC Exact mediante el compilador/serializer reales del commit medido.
- Generar PNG con encoder y parámetros versionados.
- Recibir o generar WebP lossless con versión y configuración registradas.
- Recargar y comparar todos los artefactos lossless contra RGBA8 fuente.
- Rechazar tamaños suministrados sin artefacto y hash asociado.
- Comparar únicamente scopes equivalentes (`ComposedFullCanvas`).

### 11.3 Métricas

Persistir por caso:

- bytes funcionales estimados y, cuando exista autorización, bytes serializados reales en campos distintos;
- vector de error completo;
- work de compilación y render;
- regiones, candidatos, iteraciones, podas y razones;
- expresión/hash canónico, aplicación y bounds;
- tiempos tras warmup, distribución de muestras, asignaciones y MPix/s;
- hashes de fuente, raster funcional y cada baseline;
- commit, runtime, SDK, SO, arquitectura, perfil y seed.

### 11.4 Protocolo temporal

- proceso Release separado, sin debugger;
- afinidad/energía documentadas cuando estén disponibles;
- warmup hasta estabilización;
- al menos 15 muestras y reporte de mediana, p95 y dispersión;
- evaluator y rasterizador medidos por separado;
- no mezclar tiempos Python con .NET.

## 12. Fase 8 — corpus y controles

Versionar un manifest con licencia, procedencia y SHA-256. Incluir:

- A–E sintéticos corregidos;
- gradientes y color no soportado;
- texturas periódicas y aperiódicas;
- al menos 20 fotografías reales de distintas características;
- ruido blanco, ruido correlacionado y capturas con dithering;
- formas ya óptimas para primitivas SIC Exact;
- DAG y máscaras adversariales minimizados;
- resoluciones pequeñas, medianas y grandes.

Separar corpus de desarrollo y corpus ciego. Los umbrales/gates se fijan con el primero y se confirman una sola vez con el segundo para evitar ajustar el algoritmo al benchmark.

## 13. Fase 9 — comparación con el espejo Python

El harness Python seguirá siendo útil como oráculo secundario, no como sustituto del runtime .NET.

Para cada caso A–J:

1. exportar desde .NET regiones, familia seleccionada, parámetros cuantizados, error, work y estimación;
2. comparar esos campos con el espejo Python;
3. clasificar toda diferencia como bug del mirror, bug .NET o semántica no especificada;
4. versionar fixtures diferenciales después de resolverla;
5. prohibir que el mirror declare gates de rendimiento o interoperabilidad.

## 14. Automatización CI propuesta

| Job | Frecuencia | Contenido |
|---|---|---|
| `exact-regression` | cada PR | build + tests de SIC estable |
| `functional-unit` | cada PR | contratos, core, rendering, synthesis |
| `functional-integration` | cada PR | fronteras, goldens, Debug/Release |
| `functional-fuzz-smoke` | cada PR | 10 000 casos deterministas |
| `functional-benchmark-smoke` | cada PR | A–J a 32², sin gate temporal |
| `functional-fuzz-long` | nocturno | campaña prolongada y corpus de crashes |
| `functional-benchmark-full` | semanal/manual | todas las resoluciones, métricas y artifacts |

Los jobs de benchmark no deben fallar por variación de reloj salvo regresión confirmada estadísticamente. Sí deben fallar por exactitud, hashes, presupuestos, scopes o bytes ausentes.

## 15. Artefactos de salida

Cada ejecución candidata a evaluar gates producirá:

```text
benchmarks/results/<fecha>_<commit>_functional/
  environment.json
  corpus-manifest.json
  test-summary.json
  debug.trx
  release.trx
  coverage.cobertura.xml
  results.json
  results.csv
  report.md
  artifacts/
    sources/
    sic/
    png/
    webp/
    rgba-functional/
```

El reporte deberá indicar de forma visible `estimated` frente a `serialized`, exacto frente a bounded-lossy y benchmark .NET frente a referencia Python.

## 16. Gates de aceptación revisados

### Gate A — ejecutabilidad

- restore bloqueado, build Debug/Release y 100 % de tests pasan en Ubuntu y Windows;
- lista de tests descubiertos no disminuye sin aprobación.

### Gate B — semántica y seguridad

- cero divergencias de goldens/differential tests;
- 100 % de fuzz dentro de presupuesto;
- cero no finitos, overflow no controlado o asignación previa a límites.

### Gate C — síntesis útil

- línea oblicua, cuadrática y círculo positivos en tres resoluciones;
- perforación resuelta mediante composición acotada;
- fotografía, ruido, textura y casos SIC óptimos rechazados honestamente.

### Gate D — coste y rendimiento

- ninguna subestimación de work;
- memoria proporcional a framebuffer + nodos, no a muestras;
- umbrales nativos fijados antes de ejecutar el corpus ciego;
- al menos un resultado repetible que aporte valor frente al mejor baseline de igual calidad y scope.

### Gate E — posible reapertura serial

- solo después de A–D;
- requiere bytes funcionales reales, round-trip, validator/runtime separados, rechazo cruzado y nueva ADR;
- hasta entonces la decisión continúa siendo `mantener experimental`.

## 17. Orden recomendado de ejecución

1. Provisionar SDK y conseguir el primer build Debug/Release.
2. Corregir todos los fallos reales de compilación/tests sin relajar asserts.
3. Ejecutar regresión Exact Core y frontera arquitectónica.
4. Completar tabla de opcodes, topología, workspace y canonicalización.
5. Versionar goldens y prueba diferencial del rasterizador.
6. Corregir línea oblicua, familia cuadrática y composición perforada.
7. Ejecutar fuzz smoke y luego prolongado.
8. Crear runner .NET ejecutable y baselines respaldados por artefactos.
9. Ampliar a corpus real/ciego y ejecutar benchmark completo.
10. Publicar evaluación escrita de Gates A–E.

No se debe invertir en formato serial antes del paso 10.

## 18. Definición de terminado

La campaña termina cuando existe una carpeta de resultados versionada que permite a un tercero:

- restaurar y compilar el commit exacto;
- ejecutar todas las suites en Debug y Release;
- reconstruir cada resultado desde sus artifacts;
- verificar hashes y fidelidad RGBA8;
- auditar work, límites, errores y razones de rechazo;
- distinguir claramente evidencia positiva, controles negativos y limitaciones;
- emitir una decisión de gate sin depender de afirmaciones no ejecutadas.

Hasta entonces, el benchmark Python del 2026-08-04 es un diagnóstico útil, pero no constituye validación completa de la implementación .NET.

# Política normativa de candidatos, presupuestos y seguridad

## 1. Contrato de candidato

Un draft no es candidato. Un candidato admisible resulta exclusivamente del pipeline:

`Scene -> serialize bytes -> parse -> validate -> execute -> compare canonical RGBA8`.

Su evaluación inmutable contiene `artifactBytes`, SHA-256, generatorId/version, familias usadas, fidelityDeclaration, error vector observado, tamaño, validationWork, executionWork, peakMemoryBound y tiempos informativos. Bytes y raster deben corresponder al mismo hash. Un fallo en cualquier paso lo marca rechazado con diagnóstico; nunca se sustituye por estimación.

## 2. Fidelidad

Métricas sobre RGBA8, sin métrica perceptual implícita:

- `maxChannelError = max |expected-observed|` en los cuatro canales;
- `differingPixels = count(any channel differs)`;
- `squaredError = sum(channelDifference²)` en `u64` comprobado;
- `exact = all three zero`.

`Exact` exige igualdad byte a byte. `BoundedLossy(Tc,Tp,Ts)` exige simultáneamente `maxChannelError<=Tc`, `differingPixels<=Tp`, `squaredError<=Ts`, y que los límites serializados en `FIDP` coincidan con la declaración evaluada. Los umbrales son entrada versionada de política, no elegidos retroactivamente por el generador. Un candidato que mejora un límite pero viola otro se rechaza.

## 3. Coste y selección

Campos normativos: `S=artifactBytes.length`; `V=static validation units`; `R=static execution units`; `M=peak memory bound`; `E=(maxChannelError,differingPixels,squaredError)`. Tiempos de pared se registran para benchmark, pero no desempatan porque no son reproducibles.

Admisibilidad primero: formato/semántica/presupuesto válidos, declaración de fidelidad verificada y límites de política satisfechos. Se elimina un candidato si otro domina en `(E,S,V,R,M)` y mejora al menos un componente. Entre la frontera restante el selector usa orden lexicográfico versionado:

1. clase de fidelidad requerida por el usuario (si exige Exact, los candidatos lossy no existen; si permite lossy, menor `E` no gana automáticamente fuera de los umbrales);
2. menor `S`;
3. menor `R`;
4. menor `V`;
5. menor `M`;
6. menor `E` lexicográfico como salvaguarda dentro de bounded-lossy;
7. SHA-256 lexicográficamente menor.

`generatorId`, familia (Traditional/Functional/Raster/Hybrid) y orden de descubrimiento nunca desempatan. Functional amplía el conjunto: no promete ganar ni ser menor. El reporte conserva descartes y razón.

## 4. Presupuestos normativos SIC1 v1

| Recurso | Máximo |
|---|---:|
| profundidad DAG | 64 nodos |
| nodos totales | 65 536 |
| nodos por expresión | 4 096 |
| expresiones/parámetros | 16 384 / 16 384 |
| recursos tradicionales+raster | 65 535 |
| aplicaciones | 65 536 |
| bytes de artefacto | 1 GiB |
| memoria de materialización+evaluación | 1 GiB |
| trabajo DAG por muestra | 4 096 unidades |
| trabajo por píxel | 65 536 unidades |
| trabajo total por imagen | 100 000 000 000 unidades |
| subdivisiones por curva | 4 096 |

Una unidad es: nodo escalar/bool 1, nodo vector/color 2, `sqrt/SDF ellipse` 8, lectura raster 4, muestra/composición 4, segmento de curva 8. Validación suma records y aristas (1 por cada uno). El coste de una aplicación es `pixelsIntersected * samples * (DAG units + source units) + curve units`, con multiplicación saturating-to-reject. Recursos compartidos no duplican memoria persistente; buffers temporales simultáneos sí. El validador calcula una cota conservadora antes de ejecutar.

El perfil del artefacto puede declarar límites menores. El host puede aplicar límites operativos menores anunciados y devolver `Budget.HostLimit`; no puede interpretar por encima de los normativos ni producir resultado parcial.

## 5. Validación por capas y taxonomía

1. **Formato (`Format.*`)**: magic/versión, truncamiento, longitudes/overflow, CRC, padding, orden, cardinalidad física. No se construyen tablas grandes antes de pasarla.
2. **Semántica (`Semantic.*`)**: IDs/referencias, ciclo/topología, tipos/aridad, canonicalidad, dominios, degeneración, transformación, output/slot, recursos y orden de composición.
3. **Presupuesto (`Budget.*`)**: Depth, Nodes, Parameters, Resources, Memory, PerPixelWork, ImageWork, CurveSubdivisions, HostLimit.

El primer error por orden `(chunk offset, record index, field)` es diagnóstico principal; se pueden acumular más sin ejecutar. La categoría es estable y nunca se reporta una violación de presupuesto como archivo truncado ni viceversa.

## 6. Reglas numéricas y degeneración

Se rechazan antes de ejecutar: overflow al decodificar/calcular cotas; valores fuera del Q format; dimensiones/radios/stroke/smoothing no positivos; ellipse con radio cero; segmento/linea con puntos coincidentes; transformación no invertible; bounds vacíos; subdivisiones cero; índices futuros; expresión sin root; valores de color/alfa fuera de rango. Operaciones no tienen NaN/infinito porque SIC1 no usa float. Overflow intermedio no satura salvo operaciones de color explícitamente saturating: produce `Semantic.NumericOverflow`.

Una geometría válida puede quedar completamente fuera del canvas (no-op con trabajo cero después de clipping); una degeneración de parámetros es inválida. `select` es eager para coste y ambos brazos deben ser válidos. No existe cortocircuito que oculte una operación peligrosa.

## 7. Resistencia a agotamiento

- Validar longitudes y límites con streaming/aritmética comprobada antes de reservar.
- Ciclos por DFS iterativo con arrays acotados; nunca recursión del host.
- No expandir símbolos, patrones o DAG a árboles: mantener referencias e internación.
- Calcular bounds de trabajo/memoria antes de buffers de canvas o evaluación.
- Cancelación del host solo aborta con error; no cambia raster válido.
- Cache por `(expression,parameterSet,sample)` solo como optimización acotada y descartable; el contrato no depende de ella.
- Fuzz obligatorio para parser, tablas, DAG y presupuestos; corpus adversarial incluye ciclos, fan-out, bounds gigantes, transformaciones límite, CRC/truncamiento y work overflow.

## 8. Validación previa obligatoria

Un `ValidatedArtifact` sella hash, referencias resueltas, topología, costes y memoria. Execution verifica que el hash/sello pertenece a la misma instancia y no acepta `Scene` o bytes directos. Así un artefacto diseñado para agotar recursos es rechazado antes de recorrer píxeles.

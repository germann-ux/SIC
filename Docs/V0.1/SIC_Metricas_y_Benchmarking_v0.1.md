# SIC — Métricas y Benchmarking v0.1

**Estado:** Borrador técnico inicial  
**Nombre oficial del proyecto:** SIC — *Sucesión Image Codec*  
**Documento:** Métricas y Benchmarking  
**Versión del documento:** 0.1  
**Idioma base:** Español  

---

## 1. Propósito del documento

Este documento define el marco inicial de **métricas y benchmarking** para **SIC v0.1**. Su propósito es establecer, de forma clara y verificable, cómo debe evaluarse el sistema en términos de:

- tamaño de representación,
- fidelidad visual,
- costo de compilación,
- costo de renderizado,
- uso de memoria,
- estabilidad semántica,
- y adecuación al dominio de uso.

La función de este documento es evitar afirmaciones vagas o triunfalistas sobre SIC. A partir de aquí, toda declaración del tipo “SIC mejora”, “SIC gana” o “SIC no conviene” debe poder apoyarse en un esquema de medición reproducible.

---

## 2. Rol de este documento dentro del proyecto

Este documento existe porque SIC no es un sistema que pueda evaluarse con una sola cifra.

La **Especificación General** ya establece que SIC es un sistema especializado, no universal. El **Modelo Matemático y Teórico** ya indica que la ventaja depende de la complejidad descriptiva relativa de cada imagen. La **ISA**, el **Formato**, la **Máquina de Renderizado**, el **Perfil Mínimo Implementable** y el **Compilador PNG → SIC** fijan el sistema técnico. Lo que falta aquí es responder:

> ¿Cómo se demuestra, con datos, cuándo SIC aporta valor real y cuándo no?

Este documento responde precisamente eso.

---

## 3. Principio rector de evaluación

La evaluación de SIC debe regirse por el siguiente principio:

> SIC no se evalúa por “ganar siempre”, sino por comportarse correctamente y aportar ventaja medible donde su modelo estructural tiene sentido.

Esto implica dos cosas importantes:

1. Una derrota de SIC sobre fotografías o texturas caóticas no invalida el proyecto.  
2. Una victoria de SIC sobre UI, iconografía, sprites estructurados o fondos geométricos sí tiene valor técnico real.

Por tanto, el benchmarking de SIC debe ser **selectivo, honesto y multidimensional**.

---

## 4. Objetivos del sistema de benchmarking

El sistema de benchmarking debe permitir responder, como mínimo, las siguientes preguntas:

1. ¿Cuánto pesa SIC frente a formatos raster de referencia?
2. ¿Qué costo tiene compilar PNG → SIC?
3. ¿Qué costo tiene renderizar SIC?
4. ¿Qué tanta fidelidad visual conserva SIC en modo exacto o aproximado?
5. ¿En qué clases de imágenes SIC tiende a ganar, empatar o perder?
6. ¿Qué instrucciones, recursos o decisiones del compilador explican esos resultados?
7. ¿Qué perfil implementable del sistema está siendo medido?

---

## 5. Unidad de evaluación

La unidad de evaluación fundamental debe ser el **caso de benchmark**, definido como una entrada visual concreta sometida a un protocolo uniforme de comparación.

Cada caso debe incluir, como mínimo:

- imagen de entrada,
- clase o categoría semántica,
- perfil de compilación activo,
- salida SIC generada o rechazo,
- salidas raster de referencia,
- métricas medidas,
- y trazabilidad de herramientas usadas.

---

## 6. Clases de benchmark

Para que los resultados de SIC tengan sentido, el dataset debe estar segmentado por clases. Se propone, como mínimo, la siguiente taxonomía.

### 6.1 Clase A — UI e iconografía

Incluye:

- botones,
- tarjetas,
- banners,
- badges,
- iconos simples,
- overlays,
- paneles.

Esta es una de las clases más importantes para SIC.

### 6.2 Clase B — Sprites estructurados

Incluye:

- sprites estilizados,
- personajes o elementos 2D con pocos colores y estructura clara,
- assets con sombras simples.

### 6.3 Clase C — Pixel art limpio

Incluye:

- pixel art con paleta limitada,
- tiles simples,
- íconos retro,
- patrones modulares.

### 6.4 Clase D — Fondos geométricos y gradientes

Incluye:

- fondos planos,
- gradientes lineales simples,
- composiciones abstractas de bloques,
- fondos UI.

### 6.5 Clase E — Repetición o modularidad

Incluye:

- imágenes con elementos repetidos,
- mosaicos,
- íconos duplicados,
- estructuras aptas para `SYMB`.

### 6.6 Clase F — Ilustración intermedia

Incluye:

- arte con cierta estructura,
- imágenes con mezcla de formas claras y detalle local moderado.

### 6.7 Clase G — Fotografía y alta entropía

Incluye:

- fotos,
- texturas orgánicas,
- ruido visual,
- ilustración muy detallada.

Esta clase es crítica para mostrar honestidad del sistema.

---

## 7. Conjuntos de comparación

Todo benchmark de SIC debe compararse contra al menos una familia raster de referencia.

### 7.1 Baselines obligatorios

Se recomienda usar como mínimo:

- PNG de entrada original
- PNG reconstruido desde SIC, cuando aplique

### 7.2 Baselines recomendados

Si el entorno lo permite, conviene comparar también contra:

- WebP lossless
- WebP lossy
- un raster sin comprimir equivalente en RGBA8, para contexto bruto

### 7.3 Regla de equidad

Las comparaciones deben especificar claramente:

- si se comparan formatos lossless o no,
- si la entrada fue normalizada,
- y si la métrica evalúa exactitud o aproximación.

---

## 8. Modos de benchmark

El benchmarking debe distinguir explícitamente el modo operativo del compilador.

### 8.1 Modo exacto

El compilador solo acepta una salida SIC si la reconstrucción coincide exactamente con la imagen de entrada según el criterio del perfil.

### 8.2 Modo aproximado

El compilador puede emitir una representación visualmente cercana, siempre que el error quede dentro de umbrales definidos.

### 8.3 Modo selectivo

El compilador puede rechazar la compilación si la imagen no conviene para SIC. Ese rechazo también forma parte del benchmark y debe registrarse como resultado legítimo.

---

## 9. Métricas principales

El sistema de benchmarking de SIC v0.1 debe considerar, al menos, las siguientes métricas.

### 9.1 Tamaño de representación final

Mide el tamaño total de la salida SIC o de la referencia comparada.

#### Nombre sugerido
`OutputSizeBytes`

#### Unidad
bytes

#### Interpretación
Permite comparar el peso del archivo SIC frente a PNG, WebP u otra referencia.

---

### 9.2 Ratio de compresión relativo

Mide la relación entre un baseline raster y la salida SIC.

#### Nombre sugerido
`CompressionRatioVsPng`

#### Fórmula conceptual

```text
CompressionRatioVsPng = Size(PNG baseline) / Size(SIC output)
```

#### Interpretación
- valor mayor que 1: SIC es más pequeño
- valor cercano a 1: empate aproximado
- valor menor que 1: SIC es peor en tamaño

---

### 9.3 Delta absoluto de tamaño

Mide la diferencia absoluta de bytes entre baseline y SIC.

#### Nombre sugerido
`SizeDeltaBytes`

#### Fórmula conceptual

```text
SizeDeltaBytes = Size(SIC) - Size(Baseline)
```

#### Interpretación
- negativo: SIC reduce tamaño
- positivo: SIC aumenta tamaño

---

### 9.4 Tiempo de compilación

Mide el tiempo necesario para transformar la imagen de entrada en programa SIC.

#### Nombre sugerido
`CompileTimeMs`

#### Unidad
milisegundos

#### Alcance
Debe incluir:

- análisis,
- segmentación,
- selección de primitivas,
- validación,
- y serialización opcional si esta forma parte del pipeline medido

---

### 9.5 Tiempo de renderizado

Mide cuánto tarda la máquina de renderizado en reconstruir la salida raster desde el archivo o programa SIC.

#### Nombre sugerido
`RenderTimeMs`

#### Unidad
milisegundos

#### Alcance
Debe medirse de forma separada para no confundir costo de compilación con costo de ejecución.

---

### 9.6 Memoria máxima de trabajo

Mide el máximo de memoria usado por compilador o renderer durante la ejecución del benchmark.

#### Nombre sugerido
`PeakMemoryBytes`

#### Unidad
bytes o megabytes

#### Observación
Se recomienda medir por separado:

- memoria del compilador
- memoria del renderer

---

### 9.7 Recuento de instrucciones emitidas

Mide la cantidad de instrucciones en el programa SIC generado.

#### Nombre sugerido
`InstructionCount`

#### Unidad
conteo entero

#### Valor analítico
Sirve para correlacionar compacidad, costo de ejecución y complejidad estructural.

---

### 9.8 Recuento de símbolos emitidos

Mide cuántos recursos `SYMB` fueron emitidos por el compilador.

#### Nombre sugerido
`SymbolCount`

#### Unidad
conteo entero

#### Valor analítico
Permite analizar cuándo la reutilización estructural realmente está ocurriendo.

---

### 9.9 Profundidad máxima de estado o llamadas

Puede medirse, cuando aplique, la complejidad del programa generado.

#### Nombres sugeridos
- `MaxStateStackDepthObserved`
- `MaxSymbolCallDepthObserved`

#### Valor analítico
Sirve para entender costo operacional y riesgo estructural del programa emitido.

---

## 10. Métricas de fidelidad visual

El benchmarking de SIC no puede limitarse al tamaño. Debe medir qué tan bien representa la imagen.

### 10.1 Igualdad exacta por píxel

#### Nombre sugerido
`PixelExactMatch`

#### Tipo
booleano

#### Significado
Verdadero si cada píxel de la reconstrucción coincide exactamente con la imagen de entrada.

Esta métrica es central en modo exacto.

---

### 10.2 Error absoluto medio por canal

#### Nombre sugerido
`MeanAbsoluteChannelError`

#### Tipo
real

#### Interpretación
Mide la diferencia promedio por canal entre la imagen original y la reconstruida.

---

### 10.3 Error máximo por píxel

#### Nombre sugerido
`MaxPixelError`

#### Tipo
entero o real

#### Interpretación
Sirve para detectar outliers visuales que una media podría ocultar.

---

### 10.4 Error sobre alfa

#### Nombre sugerido
`AlphaError`

#### Interpretación
Especialmente importante en UI, iconos y sprites con transparencia.

---

### 10.5 Cobertura del error

#### Nombre sugerido
`ErrorCoveragePercent`

#### Interpretación
Porcentaje del área de imagen donde se detecta diferencia no nula.

---

## 11. Métricas operativas del compilador

Además de las métricas visibles al usuario, el compilador debe reportar señales internas útiles para ingeniería.

### 11.1 Candidatos evaluados

#### Nombre sugerido
`CandidatePrimitiveCount`

### 11.2 Regiones segmentadas

#### Nombre sugerido
`SegmentCount`

### 11.3 Rechazo temprano

#### Nombre sugerido
`RejectedEarly`

### 11.4 Motivo de rechazo

#### Nombre sugerido
`RejectReason`

#### Valores posibles en v0.1
- baja estructurabilidad
- tamaño SIC no competitivo
- error visual fuera de umbral
- límite operativo excedido
- perfil no compatible
- compilación no implementada para ese caso

---

## 12. Métricas de robustez y validez

### 12.1 Tasa de archivos válidos generados

#### Nombre sugerido
`ValidOutputRate`

#### Significado
Proporción de compilaciones aceptadas que generan un archivo SIC válido según el validador.

### 12.2 Tasa de fallos del renderer

#### Nombre sugerido
`RenderFailureRate`

#### Significado
Proporción de archivos SIC generados que luego fallan en tiempo de render.

### 12.3 Tasa de rechazo correcto

#### Nombre sugerido
`ExpectedRejectRate`

#### Significado
Cuántos casos claramente no aptos para SIC fueron rechazados de forma explícita.

Esto es útil porque rechazar bien también es una capacidad importante del sistema.

---

## 13. Métrica compuesta de adecuación

Aunque SIC no debe resumirse en una sola puntuación, puede ser útil definir una métrica compuesta para análisis exploratorio.

### 13.1 Nombre sugerido
`SicSuitabilityScore`

### 13.2 Naturaleza

No debe tratarse como verdad absoluta ni como métrica normativa única. Solo como indicador auxiliar.

### 13.3 Factores posibles
Puede combinar, por ejemplo:

- mejora de tamaño,
- fidelidad visual,
- tiempo de compilación,
- tiempo de render,
- y claridad estructural.

### 13.4 Precaución

No debe usarse para ocultar el desglose real de resultados.

---

## 14. Protocolo mínimo de benchmark

Todo benchmark serio de SIC v0.1 debe seguir un protocolo reproducible.

### 14.1 Paso 1 — Selección del caso

Elegir una imagen de entrada con categoría conocida.

### 14.2 Paso 2 — Normalización

Verificar dimensiones, formato y consistencia de entrada.

### 14.3 Paso 3 — Compilación

Ejecutar el compilador con perfil, flags y límites declarados.

### 14.4 Paso 4 — Registro de resultado

Registrar:

- archivo SIC generado o rechazo,
- tiempo de compilación,
- reporte del compilador.

### 14.5 Paso 5 — Renderización

Ejecutar la máquina de renderizado sobre la salida SIC.

### 14.6 Paso 6 — Comparación visual

Comparar imagen reconstruida contra la entrada.

### 14.7 Paso 7 — Comparación de tamaño

Comparar el tamaño SIC contra los baselines definidos.

### 14.8 Paso 8 — Reporte final

Guardar todas las métricas en una estructura reproducible.

---

## 15. Repeticiones y estabilidad

### 15.1 Razón

Las mediciones temporales pueden variar. Por ello, las métricas de tiempo deben tomarse con múltiples repeticiones.

### 15.2 Recomendación mínima

Para cada caso, se recomienda medir al menos:

- 5 repeticiones para `CompileTimeMs`
- 10 repeticiones para `RenderTimeMs`

### 15.3 Reporte sugerido

No debe reportarse solo una muestra aislada. Se recomienda informar:

- mínimo,
- máximo,
- media,
- mediana,
- desviación estándar si aplica.

---

## 16. Organización del dataset de benchmark

Se recomienda mantener un dataset explícito, versionado y trazable.

### 16.1 Estructura sugerida

```text
benchmarks/
  class_a_ui/
  class_b_sprites/
  class_c_pixel_art/
  class_d_gradients/
  class_e_repetition/
  class_f_illustration/
  class_g_photography/
```

### 16.2 Metadatos del caso

Cada caso debería incluir, idealmente:

- nombre
- categoría
- dimensiones
- descripción corta
- origen
- si es expected-win, expected-neutral o expected-reject

### 16.3 Regla de honestidad

El dataset no debe componerse solo de imágenes “bonitas para SIC”. Debe incluir también casos donde razonablemente SIC pierda o sea rechazado.

---

## 17. Resultados esperados por clase

No como garantía, sino como hipótesis inicial de benchmark, se espera algo así:

### 17.1 Clase A — UI e iconografía
SIC debería mostrar buen desempeño en tamaño y fidelidad.

### 17.2 Clase B — Sprites estructurados
SIC debería mostrar resultados mixtos pero potencialmente favorables.

### 17.3 Clase C — Pixel art limpio
SIC puede competir, aunque PNG con paleta ya es fuerte.

### 17.4 Clase D — Fondos geométricos y gradientes
SIC debería rendir muy bien.

### 17.5 Clase E — Repetición o modularidad
SIC debería mostrar una de sus mayores ventajas si `SYMB` se usa bien.

### 17.6 Clase F — Ilustración intermedia
Resultados inciertos o mixtos.

### 17.7 Clase G — Fotografía y alta entropía
SIC debería empatar, perder o rechazar.

Registrar esto es importante porque permite validar o refutar la hipótesis del proyecto.

---

## 18. Benchmark del perfil mínimo implementable

Mientras SIC esté en fase temprana, las métricas deben alinearse con el Perfil Mínimo Implementable v0.1.

Eso significa que el benchmark temprano debe concentrarse sobre casos que puedan ser razonablemente expresados con:

- `CLEAR`
- `FILL_RECT`
- `FILL_ROUND_RECT`
- `FILL_CIRCLE`
- `FILL_POLYGON`
- `FILL_LINEAR_GRADIENT`
- `DRAW_SYMBOL`
- `PUSH_STATE`
- `POP_STATE`
- `TRANSLATE`
- `SCALE`
- `SET_CLIP_RECT`

Evaluar SIC sobre casos que aún no corresponden a su perfil temprano puede ser útil como investigación, pero no debe confundirse con evaluación del núcleo mínimo.

---

## 19. Métricas para rechazo inteligente

El rechazo no debe verse como fracaso del benchmark, sino como una salida válida del sistema.

Por ello se recomienda medir también:

### 19.1 Tasa de rechazo por clase

#### Nombre sugerido
`RejectRateByClass`

### 19.2 Precisión del rechazo esperado

#### Nombre sugerido
`ExpectedRejectPrecision`

### 19.3 Tiempo invertido antes de rechazar

#### Nombre sugerido
`RejectDecisionTimeMs`

Esto ayuda a evaluar si el sistema no solo compila bien, sino que también sabe decir “no” a tiempo.

---

## 20. Formato recomendado de reporte

Cada benchmark debería producir una salida estructurada, por ejemplo en JSON o CSV.

### 20.1 Campos mínimos sugeridos

- `CaseId`
- `Class`
- `Width`
- `Height`
- `Mode`
- `Accepted`
- `RejectReason`
- `OutputSizeBytes`
- `BaselinePngSizeBytes`
- `CompressionRatioVsPng`
- `CompileTimeMs`
- `RenderTimeMs`
- `PeakMemoryBytes`
- `InstructionCount`
- `SymbolCount`
- `PixelExactMatch`
- `MeanAbsoluteChannelError`
- `MaxPixelError`
- `ErrorCoveragePercent`

### 20.2 Recomendación adicional

Guardar también:

- versión del compilador,
- versión del renderer,
- perfil activo,
- fecha de la medición,
- hash del caso de entrada.

---

## 21. Criterios de éxito temprano

Para la fase v0.1 del proyecto, puede considerarse que SIC está mostrando valor si, sobre las clases objetivo del perfil mínimo:

1. produce salidas válidas de forma consistente,
2. conserva fidelidad alta o exacta según el modo,
3. reduce tamaño en una fracción significativa de casos estructurados,
4. usa símbolos donde hay repetición real,
5. y rechaza limpiamente casos de alta entropía.

No es necesario que SIC gane en todas las clases ni en todas las métricas al mismo tiempo.

---

## 22. Criterios de fracaso técnico temprano

Señales preocupantes para la fase inicial serían, por ejemplo:

- archivos SIC generados inválidos,
- fallos frecuentes del renderer,
- tiempos de compilación absurdamente altos para casos simples,
- falta total de mejora en clases donde SIC debería destacar,
- errores visuales no controlados,
- o aceptación forzada de imágenes que deberían ser rechazadas.

Estas señales deben tratarse como problemas reales del sistema, no como simple “ruido”.

---

## 23. Lo que no debe hacerse en benchmarking

Para preservar la credibilidad del proyecto, el benchmarking de SIC no debe caer en estas prácticas:

1. escoger solo ejemplos favorables,
2. ocultar clases donde SIC pierde,
3. comparar contra baselines no equivalentes,
4. mezclar resultados exactos y aproximados sin declarar el modo,
5. reportar solo medias sin dispersión,
6. celebrar reducción de tamaño ignorando errores visuales graves,
7. o ignorar tiempos de compilación y render.

SIC necesita métricas, no marketing.

---

## 24. Roadmap natural después de v0.1

Una vez establecido el sistema de métricas v0.1, la evolución natural sería:

1. ampliar el dataset,
2. introducir métricas perceptuales más refinadas,
3. comparar entre perfiles de compilación,
4. comparar entre backends de render,
5. y construir dashboards o reportes históricos del progreso del proyecto.

Pero antes de eso, lo importante es tener un esquema pequeño, limpio y repetible.

---

## 25. Conclusión general

SIC solo puede sostenerse como proyecto serio si sus ventajas y límites se miden de forma explícita. El benchmarking no es un apéndice cosmético del sistema: es la capa que decide si una idea elegante también funciona en la realidad.

Este documento establece esa capa para v0.1. Define clases de imagen, métricas de tamaño, fidelidad, tiempo, memoria, robustez y rechazo; propone un protocolo de evaluación y deja claro que el resultado correcto de SIC no siempre es “compilar”, sino a veces también “rechazar”.

Esa honestidad es parte de la fortaleza del proyecto.

---

## 26. Resumen ejecutivo

El sistema de métricas y benchmarking de SIC v0.1 debe medir tamaño, compresión relativa, fidelidad visual, tiempo de compilación, tiempo de renderizado, memoria, recuento de instrucciones, uso de símbolos, robustez de salida y calidad del rechazo. Los benchmarks deben organizarse por clases de imágenes y compararse contra baselines raster equivalentes como PNG y, cuando convenga, WebP.

El objetivo no es demostrar superioridad universal, sino identificar con rigor dónde SIC gana, dónde empata, dónde pierde y dónde debe rechazar. Ese marco convierte a SIC en un proyecto evaluable de forma técnica y no solo conceptual.

# SIC — Especificación del Compilador PNG → SIC v0.1

**Estado:** Borrador técnico inicial  
**Nombre oficial del proyecto:** SIC — *Sucesión Image Codec*  
**Documento:** Especificación del Compilador PNG → SIC  
**Versión del documento:** 0.1  
**Idioma base:** Español  

---

## 1. Propósito del documento

Este documento define la especificación inicial del **Compilador PNG → SIC v0.1**. Su objetivo es formalizar el sistema encargado de analizar una imagen raster de entrada en formato PNG y producir, cuando resulte técnicamente conveniente, una representación equivalente o aproximada en el ecosistema SIC.

La función de este compilador no es realizar una simple traducción de bytes ni una conversión superficial de formato. Su función real es actuar como un **analizador estructural** capaz de responder, para una imagen dada, a la siguiente pregunta:

> ¿Puede esta imagen describirse de forma suficientemente compacta, válida y ejecutable mediante un programa SIC?

Este documento define las responsabilidades del compilador, su pipeline lógico, sus criterios de decisión, sus modos de operación, sus límites y su relación con el resto del sistema.

---

## 2. Relación con el resto del proyecto

El compilador PNG → SIC debe ser coherente con los documentos ya definidos del proyecto.

1. La **Especificación General** establece que SIC es un sistema especializado y no universal, por lo que el compilador debe poder decidir cuándo **sí** conviene emitir SIC y cuándo **no**.  
2. El **Modelo Matemático y Teórico** establece que SIC es valioso cuando la complejidad descriptiva relativa a SIC es menor que la representación raster de referencia.  
3. La **ISA v0.1** define el lenguaje abstracto de instrucciones sobre el cual puede construirse el programa resultante.  
4. La **Especificación del Formato `.sic` v0.1** define cómo debe serializarse el programa emitido.  
5. La **Máquina de Renderizado v0.1** define la semántica final de ejecución.  
6. El **Perfil Mínimo Implementable v0.1** delimita el subconjunto realista que vale la pena soportar primero.

Por tanto, este compilador no debe inventar semántica nueva ni producir archivos que contradigan los contratos ya fijados.

---

## 3. Naturaleza del compilador

### 3.1 Definición

El compilador PNG → SIC es un sistema que transforma una imagen PNG decodificada en:

- un **programa SIC canónico** listo para validarse y ejecutarse,
- o una **decisión explícita de rechazo** si la imagen no conviene para SIC bajo el perfil activo.

### 3.2 No es un transcodificador ciego

El compilador no debe tratar a PNG y SIC como dos formatos intercambiables en un sentido superficial. PNG es una representación raster explícita; SIC es una representación estructural ejecutable. La transformación entre ambos exige análisis.

### 3.3 Naturaleza híbrida del resultado

El compilador debe poder producir uno de tres resultados conceptuales:

1. **Compilación exacta**
2. **Compilación aproximada**
3. **No compilable o no recomendable bajo el perfil actual**

---

## 4. Alcance de la versión v0.1

La versión v0.1 del compilador tiene un alcance deliberadamente controlado.

Debe centrarse en imágenes PNG que contengan:

- formas claras,
- colores relativamente estables,
- regiones uniformes,
- gradientes simples,
- composición modular limitada,
- assets UI,
- iconografía,
- sprites o bloques visuales de baja complejidad descriptiva.

No se exige que v0.1 soporte correctamente:

- fotografías,
- ilustración orgánica compleja,
- texturas de alta entropía,
- patrones avanzados,
- ruido procedural inverso,
- ni análisis estructural profundo sobre toda clase de entrada.

La prioridad de v0.1 es demostrar que una compilación estructural limitada pero seria ya puede funcionar.

---

## 5. Objetivo operativo del compilador

El objetivo del compilador v0.1 puede expresarse así:

> Dada una imagen PNG de entrada y un perfil SIC activo, generar un programa SIC válido que minimice razonablemente el costo de representación sin violar los límites de fidelidad aceptados por dicho perfil.

Esto implica que el compilador debe equilibrar tres tensiones:

- **compacidad**,  
- **fidelidad**,  
- **costo de generación**.

---

## 6. Modelo formal del problema

Sea \(I\) una imagen PNG ya decodificada en un raster discreto y sea \(\Pi\) un perfil de compilación activo. El problema ideal del compilador consiste en encontrar un programa \(P\) tal que:

\[
E(P,\Omega) = I
\]

en el caso exacto, o bien:

\[
E(P,\Omega) = \hat{I}
\]

tal que \(\hat{I}\) cumpla restricciones de proximidad aceptadas por \(\Pi\), en el caso aproximado.

Idealmente, el compilador querría minimizar una función de costo del tipo:

\[
J(P) = \lambda_s S(P) + \lambda_e arepsilon(I,\hat{I}) + \lambda_r R(P)
\]

donde:

- \(S(P)\) es el costo serializado del programa,
- \(arepsilon(I,\hat{I})\) es el error visual,
- \(R(P)\) es el costo esperado de ejecución,
- y \(\lambda_s, \lambda_e, \lambda_r\) son pesos del perfil.

En la práctica, v0.1 no resolverá este problema de forma exacta, sino mediante heurísticas razonables.

---

## 7. Entradas del compilador

El compilador PNG → SIC v0.1 recibe como entrada al menos los siguientes elementos:

### 7.1 Imagen PNG decodificada

La entrada operativa real del compilador no son bytes PNG crudos, sino una imagen raster ya decodificada a un buffer equivalente a:

```text
width × height × RGBA8
```

### 7.2 Perfil de compilación

Debe existir un objeto o configuración equivalente a `CompilerProfile`, que indique:

- si se exige exactitud o se admite aproximación,
- qué instrucciones están habilitadas,
- si se permite paleta,
- umbrales de error aceptables,
- límites de tiempo o complejidad,
- y tamaño objetivo.

### 7.3 Opciones operativas

Opcionalmente, el compilador puede recibir:

- nombre lógico del recurso,
- metadatos de origen,
- hints del usuario,
- tamaño límite deseado,
- modo de salida (`canónico`, `.sic`, o ambos).

---

## 8. Salidas del compilador

La salida del compilador debe estar claramente tipada. Conceptualmente, puede producir:

### 8.1 Programa SIC canónico

Una estructura equivalente a `SicProgram`, lista para validarse y serializarse.

### 8.2 Archivo `.sic`

Opcionalmente, si la salida solicitada es binaria, el compilador debe producir un archivo `.sic` conforme a la especificación del formato v0.1.

### 8.3 Decisión de rechazo

Si la imagen no conviene para SIC bajo el perfil o no puede compilarse dentro de los límites definidos, el compilador debe producir una salida explícita de rechazo, no una degradación silenciosa.

### 8.4 Reporte de compilación

Se recomienda producir además un reporte estructurado con información como:

- modo usado,
- exactitud o aproximación,
- instrucciones emitidas,
- símbolos detectados,
- tamaño estimado,
- tiempo de compilación,
- y motivo de rechazo si aplica.

---

## 9. Modos de compilación

El compilador v0.1 debe distinguir, al menos, tres modos conceptuales de operación.

### 9.1 Modo exacto

En este modo, el compilador solo puede aceptar una compilación si la imagen reconstruida coincide exactamente con la entrada según el criterio definido por el perfil.

### 9.2 Modo aproximado

En este modo, el compilador puede aceptar una salida cuya imagen reconstruida difiera de la original dentro de umbrales explícitos.

### 9.3 Modo selectivo o híbrido

En este modo, el compilador puede decidir que la imagen **no debe** convertirse a SIC y devolver rechazo fundamentado.

Este debe ser el modo recomendado por defecto del sistema general.

---

## 10. Principios rectores del compilador

### 10.1 Fidelidad al estándar SIC

El compilador no puede emitir construcciones fuera de la ISA o del formato declarados.

### 10.2 Honestidad estructural

No debe prometer éxito universal ni tratar de forzar SIC sobre imágenes que no tienen estructura suficiente.

### 10.3 Coste razonable de compilación

El proceso debe ser útil en la práctica. Una compilación absurdamente costosa puede invalidar el valor del pipeline.

### 10.4 Acotamiento

El compilador debe operar bajo límites de tiempo, memoria y profundidad analítica razonables.

### 10.5 Separación entre análisis y serialización

La lógica de análisis estructural no debe confundirse con la mera escritura binaria del archivo final.

---

## 11. Pipeline lógico del compilador

El compilador v0.1 debe organizarse en fases separadas.

### 11.1 Fase A — Decodificación y normalización de entrada

La imagen PNG debe convertirse en una representación raster uniforme para el análisis. Esta fase incluye:

- decodificación PNG,
- normalización a RGBA8,
- normalización de dimensiones,
- y preparación de acceso a píxel.

### 11.2 Fase B — Análisis preliminar de compilabilidad

Antes de intentar una síntesis estructural profunda, el compilador debe estimar si la imagen parece adecuada para SIC.

### 11.3 Fase C — Segmentación y extracción de regiones

La imagen debe analizarse para descubrir componentes o regiones con comportamiento visual explicable.

### 11.4 Fase D — Generación de candidatos estructurales

Para cada región o grupo relevante, el compilador debe proponer una o más representaciones candidatas en términos de primitivas SIC.

### 11.5 Fase E — Selección y ensamblado

El compilador debe escoger una combinación de candidatos que produzca un programa razonable.

### 11.6 Fase F — Normalización canónica

La salida debe convertirse a `SicProgram` canónico, ya alineado con el perfil activo.

### 11.7 Fase G — Validación y verificación

El programa resultante debe validarse y, cuando el modo lo exija, re-renderizarse para medir fidelidad.

### 11.8 Fase H — Serialización opcional

Si se solicita archivo `.sic`, la representación canónica debe serializarse conforme al formato v0.1.

---

## 12. Fase A — Decodificación y normalización

### 12.1 Resultado de la fase

El resultado mínimo debe ser una entidad equivalente a:

- `NormalizedRaster`
- `Width`
- `Height`
- buffer RGBA8
- y metadatos de entrada relevantes

### 12.2 Normalización de alpha

La fase debe preservar el canal alfa de la imagen original.

### 12.3 Transparencia vacía

Se recomienda detectar regiones completamente transparentes para que puedan ser ignoradas o tratadas con menor prioridad estructural.

### 12.4 Restricción

El compilador no debe alterar silenciosamente el contenido visual en esta fase, salvo normalizaciones declaradas por perfil.

---

## 13. Fase B — Análisis preliminar de compilabilidad

Esta fase tiene como objetivo evitar trabajo costoso innecesario sobre entradas claramente inadecuadas.

### 13.1 Señales estructurales útiles

El compilador puede estimar, entre otros, los siguientes indicadores:

- cantidad de colores únicos,
- concentración de colores dominantes,
- proporción de regiones uniformes,
- continuidad de bordes,
- cantidad de componentes conectados,
- regularidad geométrica aparente,
- repetición local,
- complejidad de alpha,
- y densidad de variación local.

### 13.2 Señales de rechazo temprano

Una imagen puede marcarse como poco recomendable para SIC si exhibe, por ejemplo:

- altísima variación local,
- demasiados colores con baja repetición,
- textura orgánica sin regiones explicables,
- o microdetalle distribuido de forma caótica.

### 13.3 Naturaleza heurística

Esta fase no determina aún la imposibilidad matemática de compilar, sino la conveniencia operativa de seguir intentando.

---

## 14. Fase C — Segmentación y extracción de regiones

La compilación a SIC exige descomponer la imagen en partes explicables.

### 14.1 Objetivo

Obtener una representación intermedia equivalente a una cobertura ordenada del dominio visual en regiones candidatas.

### 14.2 Tipos de regiones de interés en v0.1

El compilador debe poder detectar, al menos de forma heurística, regiones compatibles con:

- color sólido,
- rectángulo sólido,
- rectángulo redondeado,
- círculo aproximado,
- polígono simple,
- gradiente lineal,
- y grupos repetidos que puedan promoverse a símbolo.

### 14.3 Resultado de la fase

El resultado de esta fase puede modelarse como una lista de regiones o nodos de análisis, cada uno con:

- bbox,
- máscara o conjunto de píxeles cubiertos,
- estadísticas visuales,
- y familia de primitivas candidatas.

---

## 15. Fase D — Generación de candidatos estructurales

Para cada región detectada, el compilador debe proponer una o más hipótesis SIC.

### 15.1 Candidatos mínimos obligatorios en v0.1

Se recomienda generar candidatos para:

- `CLEAR`
- `FILL_RECT`
- `FILL_ROUND_RECT`
- `FILL_CIRCLE`
- `FILL_POLYGON`
- `FILL_LINEAR_GRADIENT`

### 15.2 Candidatos de reutilización

Si se detectan subestructuras repetidas con suficiente similitud, el compilador puede proponer:

- un chunk `SYMB`
- y una o varias instrucciones `DRAW_SYMBOL`

### 15.3 Información asociada a cada candidato

Cada candidato debe llevar al menos:

- costo serial estimado,
- error estimado,
- área cubierta,
- prioridad de selección,
- y compatibilidad con el perfil.

---

## 16. Fase E — Selección y ensamblado del programa

### 16.1 Problema real

Una vez generados múltiples candidatos, el compilador debe escoger una combinación consistente de ellos.

### 16.2 Criterio general

La salida seleccionada debe minimizar razonablemente:

- redundancia,
- costo serial,
- error visual,
- y complejidad innecesaria.

### 16.3 Heurística recomendada para v0.1

En v0.1 se recomienda usar una estrategia pragmática y no maximalista:

1. emitir primero fondo global si existe (`CLEAR`),
2. resolver regiones grandes y simples,
3. después regiones locales más pequeñas,
4. promover a símbolo solo cuando la repetición sea clara,
5. detener la compilación si el costo deja de parecer competitivo.

### 16.4 Restricción

El ensamblado final debe respetar el orden visual requerido por la superposición de regiones.

---

## 17. IR del compilador

Para no mezclar análisis con salida final, se recomienda una representación intermedia explícita.

### 17.1 Naturaleza del IR

Debe existir un **Compiler IR** capaz de representar:

- regiones detectadas,
- candidatos de primitiva,
- grupos repetidos,
- costos estimados,
- orden de composición,
- y decisiones de selección.

### 17.2 Razón de ser

Esta capa evita que el compilador produzca instrucciones finales demasiado pronto y permite:

- comparar hipótesis,
- optimizar,
- rechazar compilación si conviene,
- y generar mejores reportes.

---

## 18. Política de emisión de símbolos

### 18.1 Principio

Los símbolos deben emitirse solo cuando su reutilización reduzca de forma real el costo total o mejore la claridad estructural del programa.

### 18.2 Casos razonables en v0.1

Se recomienda emitir símbolos cuando existan:

- instancias visualmente idénticas o casi idénticas,
- misma geometría bajo distintas traslaciones o escalas,
- o grupos de instrucciones repetidos varias veces.

### 18.3 Política conservadora

Si la detección de símbolos no es suficientemente robusta, es preferible no emitir `SYMB` en esa compilación concreta antes que producir una estructura confusa o frágil.

---

## 19. Política de paleta

### 19.1 Regla general

La paleta debe tratarse como una optimización opcional y no como un requisito del compilador v0.1.

### 19.2 Cuándo conviene

Se recomienda considerar `PLTE` cuando:

- el número de colores efectivos es moderado,
- los colores se repiten bastante,
- y la indexación reduce realmente el tamaño estimado.

### 19.3 Cuándo no conviene

Si la imagen usa muchos colores distintos con baja repetición, puede ser mejor emitir colores directos RGBA.

### 19.4 Restricción de simplicidad

La decisión de usar paleta no debe complicar innecesariamente la primera versión del compilador.

---

## 20. Política de exactitud y verificación

### 20.1 Exactitud estricta

En modo exacto, el compilador debe re-renderizar el programa SIC generado y comparar el resultado con la imagen original. Si existe cualquier diferencia no permitida por el perfil, la compilación debe fallar o pasar a modo rechazo.

### 20.2 Aproximación controlada

En modo aproximado, la aceptación depende de métricas y umbrales explícitos.

### 20.3 Métricas mínimas recomendadas para v0.1

Sin obligar aún una teoría perceptual sofisticada, v0.1 puede apoyarse en medidas simples como:

- igualdad exacta por píxel,
- error absoluto medio por canal,
- error máximo por píxel,
- discrepancia sobre alpha,
- y cobertura espacial del error.

### 20.4 Recomendación

El compilador debe registrar la métrica usada y sus valores en el reporte de compilación.

---

## 21. Política de rechazo

El compilador debe poder rechazar una imagen PNG para SIC de forma limpia y explícita.

### 21.1 Casos típicos de rechazo

- baja estructurabilidad detectada,
- costo estimado SIC no competitivo,
- incapacidad de cumplir el perfil exacto,
- error aproximado fuera de umbral,
- límites operativos excedidos,
- o ausencia de candidatos estructurales útiles.

### 21.2 Prohibición

No debe producirse un archivo SIC “porque sí” si el compilador estima que el resultado es peor que no compilar.

### 21.3 Resultado recomendado

El rechazo debe devolver información útil:

- motivo principal,
- métricas observadas,
- y etapa en la que se tomó la decisión.

---

## 22. Límites operativos del compilador

### 22.1 Propósito

El compilador también debe protegerse de entradas costosas o patológicas.

### 22.2 Límites recomendados

Se recomienda incorporar al menos:

- tamaño máximo de imagen de entrada,
- tiempo máximo de análisis,
- número máximo de regiones candidatas,
- número máximo de hipótesis por región,
- profundidad máxima de agrupación,
- y memoria máxima de trabajo.

### 22.3 Política de fallo

Si se rebasa un límite, el compilador debe fallar o rechazar la compilación explícitamente.

---

## 23. Subconjunto emitible en el compilador v0.1

Por coherencia con el Perfil Mínimo Implementable, el compilador v0.1 debe limitar su emisión principal a:

- `END`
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

### 23.1 Emisión opcional temprana

Puede considerarse soporte opcional futuro cercano para:

- `FILL_ELLIPSE`
- `STROKE_RECT`
- `STROKE_CIRCLE`
- `ROTATE`

### 23.2 Emisión excluida en v0.1

No se requiere que el compilador v0.1 emita:

- `DRAW_PATTERN`
- `FILL_RADIAL_GRADIENT`
- `FILL_NOISE`

---

## 24. Relación con el formato `.sic`

### 24.1 Programa canónico antes que bytes

El compilador debe generar primero una representación canónica equivalente a `SicProgram`.

### 24.2 Serialización posterior

Solo después de la validación y verificación debe serializarse el archivo `.sic`, si esa salida fue solicitada.

### 24.3 Símbolos como chunks

Si el compilador decide emitir reutilización estructural, debe materializar los símbolos en chunks `SYMB` según la especificación del formato, no como instrucciones `DEFINE_SYMBOL` inline dentro del stream `CODE`.

---

## 25. Relación con la máquina de renderizado

### 25.1 Regla de coherencia

Toda salida emitida por el compilador debe poder interpretarse de forma correcta por la máquina de renderizado SIC v0.1.

### 25.2 Consecuencia

El compilador no debe asumir semánticas “implícitas” que el renderer no conozca. Todo lo emitido debe estar plenamente definido por la ISA y la máquina de render.

---

## 26. Arquitectura física recomendada del compilador

Dentro de la solución global del proyecto, el compilador debe residir en un módulo equivalente a `Sic.Compiler`.

### 26.1 Subcomponentes recomendados

Se recomienda estructurarlo con capas como:

- `InputDecoding`
- `RasterAnalysis`
- `Segmentation`
- `PrimitiveFitting`
- `SymbolDetection`
- `CostModel`
- `ProgramAssembly`
- `Verification`
- `SerializationBridge`

### 26.2 Relación con otros módulos

El compilador puede depender de:

- `Sic.Contracts`
- `Sic.Core.FSharp`
- `Sic.Validation`
- `Sic.Rendering`
- y `Sic.Format`

según la arquitectura ya recomendada para el proyecto.

---

## 27. Casos de prueba mínimos del compilador

El compilador PNG → SIC v0.1 debería validarse al menos con una pequeña batería de entrada.

### 27.1 Caso A — Botón simple

PNG con fondo transparente y un rectángulo redondeado sólido.

**Objetivo:** generar `FILL_ROUND_RECT`.

### 27.2 Caso B — Badge con círculo

PNG con fondo transparente y figura circular.

**Objetivo:** generar `FILL_CIRCLE`.

### 27.3 Caso C — Panel con gradiente

PNG que contenga una región principal con gradiente lineal.

**Objetivo:** generar `FILL_LINEAR_GRADIENT`.

### 27.4 Caso D — Ícono modular repetido

PNG con dos o más formas iguales repetidas.

**Objetivo:** evaluar emisión de `SYMB` + `DRAW_SYMBOL`.

### 27.5 Caso E — Imagen no recomendable

PNG fotográfico o con textura caótica.

**Objetivo:** comprobar rechazo limpio.

---

## 28. Criterios para considerar viable el compilador v0.1

El compilador v0.1 puede considerarse exitoso si logra:

1. aceptar PNG estructurados simples,
2. generar programas SIC válidos,
3. producir salidas visualmente coherentes,
4. rechazar entradas inadecuadas de forma explícita,
5. operar dentro de tiempos razonables,
6. y mantener compatibilidad estricta con el perfil mínimo implementable.

No necesita aún:

- encontrar siempre la representación óptima,
- soportar toda la ISA,
- competir en todas las clases de imágenes,
- ni vencer empíricamente a PNG en todos los casos.

---

## 29. Lo que v0.1 sí demuestra

Si este compilador funciona, demuestra algo muy importante:

- que SIC no solo puede escribirse manualmente,
- sino también **sintetizarse** desde una imagen raster real cuando la estructura lo permite.

Eso significa que SIC ya no sería únicamente una idea de representación o un formato para archivos hechos a mano; se convertiría en un destino computacional alcanzable para ciertos activos visuales.

---

## 30. Lo que v0.1 todavía no pretende demostrar

El compilador v0.1 no pretende demostrar todavía:

- compilación universal,
- minimización óptima global,
- extracción perfecta de toda estructura posible,
- ni superioridad total frente a otros formatos.

Su propósito es mucho más preciso y sano:

> demostrar que existe una ruta práctica desde PNG hacia SIC para una familia útil de imágenes estructuradas.

---

## 31. Conclusión general

El compilador PNG → SIC v0.1 debe entenderse como un sistema de análisis, síntesis y decisión, no como una simple conversión de formato. Su responsabilidad es detectar estructura, proponer descripciones SIC razonables, verificar fidelidad y rechazar entradas donde el paradigma no aporte valor.

Esta definición es crucial para la salud del proyecto. Si el compilador se diseña con esa honestidad desde el inicio, SIC podrá crecer como un sistema real y especializado, en lugar de convertirse en una promesa universal imposible de sostener.

---

## 32. Resumen ejecutivo

El compilador PNG → SIC v0.1 toma una imagen PNG decodificada, analiza su estructura, genera candidatos de primitivas SIC, ensambla un programa canónico compatible con la ISA y el perfil mínimo, lo valida, lo verifica y, si corresponde, lo serializa al formato `.sic`.

Su diseño debe ser selectivo, acotado y honesto: debe compilar bien donde existe estructura suficiente y rechazar explícitamente donde SIC no resulta una representación adecuada.

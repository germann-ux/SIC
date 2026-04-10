# SIC — Máquina de Renderizado v0.1

**Estado:** Borrador técnico inicial  
**Nombre oficial del proyecto:** SIC — *Sucesión Image Codec*  
**Documento:** Máquina de Renderizado  
**Versión del documento:** 0.1  
**Idioma base:** Español  

---

## 1. Propósito del documento

Este documento define la **Máquina de Renderizado** de **SIC v0.1**, es decir, el modelo formal mediante el cual un archivo `.sic` válido se transforma en una salida visual rasterizada.

Su propósito es establecer un contrato claro para cualquier implementación compatible, de modo que dos renderizadores distintos produzcan resultados equivalentes al interpretar el mismo archivo dentro del mismo perfil.

La máquina de renderizado no reemplaza la especificación del formato ni la ISA; las complementa. La ISA define **qué significa** cada instrucción y el formato define **cómo se serializa**. Este documento define **cómo se ejecuta**.

---

## 2. Objetivo de la máquina de renderizado

La máquina de renderizado de SIC tiene como objetivo principal:

> ejecutar de forma determinista, finita y validable un programa SIC sobre un canvas 2D, produciendo una representación rasterizada final.

A partir de ese objetivo, la máquina debe garantizar:

- consistencia entre implementaciones,
- predictibilidad visual,
- separación clara entre validación, carga y ejecución,
- compatibilidad con la ISA v0.1,
- y ausencia de comportamiento arbitrario no documentado.

---

## 3. Alcance de la versión v0.1

La versión v0.1 de la máquina de renderizado está diseñada para cubrir:

- creación del canvas base,
- carga de recursos auxiliares,
- ejecución del stream principal,
- mantenimiento del estado gráfico,
- rasterización de primitivas,
- aplicación de transformaciones,
- aplicación de clipping,
- uso de paleta,
- instanciación de símbolos y patrones,
- generación procedural mínima,
- y políticas básicas de error.

No es objetivo de esta versión definir:

- aceleración por GPU,
- antialiasing avanzado obligatorio,
- composición por capas complejas,
- filtros de imagen pesados,
- modos sofisticados de mezcla,
- interpolación HDR,
- ni ejecución paralela normativa.

Todo eso podrá ser ampliado en versiones posteriores, siempre que no rompa el determinismo base.

---

## 4. Modelo general de ejecución

La máquina de renderizado de SIC opera sobre cuatro bloques principales:

1. **Archivo cargado**  
2. **Recursos decodificados**  
3. **Estado gráfico activo**  
4. **Canvas de salida**

Conceptualmente, el proceso puede expresarse así:

```text
Archivo .sic
    -> Validación estructural
    -> Carga de recursos
    -> Inicialización del canvas
    -> Ejecución secuencial del programa
    -> Imagen rasterizada final
```

En forma resumida:

```text
Render(ArchivoSIC) -> BitmapFinal
```

---

## 5. Fases normativas de la máquina

La ejecución normativa de un archivo SIC v0.1 debe dividirse en las siguientes fases lógicas.

### 5.1 Fase 1: validación estructural

Antes de ejecutar cualquier instrucción, el renderizador debe verificar:

- integridad básica del header,
- coherencia de tamaños,
- unicidad de identificadores,
- existencia del chunk `CODE`,
- validez general de streams,
- y cumplimiento de restricciones básicas del formato.

Si falla esta fase, el archivo no debe ejecutarse.

### 5.2 Fase 2: carga de recursos

Si la validación estructural resulta exitosa, el renderizador debe cargar:

- paleta (`PLTE`) si existe,
- símbolos (`SYMB`),
- patrones (`PATT`),
- metadatos opcionales (`META`) si desea conservarlos,
- y el stream principal del chunk `CODE`.

### 5.3 Fase 3: inicialización del entorno de ejecución

El renderizador debe crear:

- el canvas base,
- el estado gráfico inicial,
- la pila de estado,
- las tablas de recursos,
- y los contadores internos necesarios para evitar ejecución inválida.

### 5.4 Fase 4: ejecución del programa principal

El renderizador debe recorrer el stream principal instrucción por instrucción y aplicar cada operación al canvas conforme a la ISA.

### 5.5 Fase 5: finalización

Una vez ejecutado `END`, el canvas resultante constituye la imagen final del archivo SIC.

---

## 6. Canvas base

### 6.1 Definición

El **canvas base** es la superficie raster sobre la cual se aplican las operaciones del programa.

### 6.2 Dimensiones

Las dimensiones del canvas deben ser exactamente:

- ancho = `CanvasWidth`
- alto = `CanvasHeight`

según el header del archivo.

### 6.3 Representación interna mínima

Para v0.1, el renderizador debe poder trabajar, como mínimo, con un buffer raster equivalente a:

```text
width × height × RGBA8
```

Esto no impide que una implementación interna use precisión mayor, siempre que el resultado final sea compatible.

### 6.4 Estado inicial del canvas

El contenido inicial del canvas antes de la primera instrucción queda definido como:

- todos los píxeles en `(0, 0, 0, 0)` en RGBA,  
o
- un estado equivalente que garantice el mismo resultado tras ejecutar el programa.

La instrucción `CLEAR` suele convertir ese estado inicial en uno explícito.

---

## 7. Espacio geométrico

### 7.1 Sistema de coordenadas

La máquina de renderizado opera en un espacio cartesiano 2D con:

- origen en la esquina superior izquierda,
- eje `x` hacia la derecha,
- eje `y` hacia abajo.

### 7.2 Naturaleza de las coordenadas

En v0.1, las coordenadas se interpretan como valores `Float32` en el mismo sistema del canvas.

Por tanto:

- `x = 0` corresponde al borde izquierdo,
- `y = 0` corresponde al borde superior,
- `x = CanvasWidth` corresponde al extremo derecho del canvas,
- `y = CanvasHeight` corresponde al extremo inferior del canvas.

### 7.3 Conversión a píxel

Toda primitiva debe rasterizarse sobre el grid discreto del canvas. La implementación puede usar un algoritmo de rasterización interno razonable, pero el resultado final debe respetar la semántica geométrica declarada.

---

## 8. Estado gráfico

El **estado gráfico** es el conjunto de parámetros activos que afectan la interpretación de las instrucciones.

### 8.1 Componentes mínimos del estado gráfico

En v0.1, el estado gráfico mínimo debe incluir:

1. **Transformación activa**
2. **Clip activo**
3. **Pila de estados**

### 8.2 Estado inicial

Al iniciar la ejecución del chunk `CODE`, el estado gráfico debe ser:

- transformación identidad,
- clip igual al canvas completo,
- pila vacía.

### 8.3 Persistencia

El estado gráfico se mantiene entre instrucciones hasta que una instrucción lo modifique.

---

## 9. Transformación activa

### 9.1 Definición

La transformación activa es una transformación afín 2D aplicada a las primitivas geométricas antes de su rasterización.

### 9.2 Forma recomendada

Se recomienda representarla internamente como una matriz afín 3x3 o una forma equivalente.

### 9.3 Estado inicial

La transformación inicial es la identidad.

### 9.4 Composición

Las instrucciones `TRANSLATE`, `SCALE` y `ROTATE` deben componer su efecto con la transformación activa actual.

### 9.5 Orden de aplicación

En v0.1, la semántica normativa es:

> la transformación nueva se compone **después** de la transformación activa, preservando el orden secuencial de las instrucciones del programa.

En términos conceptuales:

```text
T_actual <- T_actual · T_nueva
```

Siempre que la implementación mantenga equivalencia geométrica coherente con el orden de instrucciones.

---

## 10. Clip activo

### 10.1 Definición

El **clip activo** es la región rectangular dentro de la cual las primitivas pueden modificar píxeles.

### 10.2 Estado inicial

El clip inicial coincide con la totalidad del canvas:

```text
[0, 0, CanvasWidth, CanvasHeight]
```

### 10.3 Modificación

La instrucción `SET_CLIP_RECT` reemplaza el clip activo por un nuevo clip rectangular expresado en coordenadas del mundo actual.

### 10.4 Efecto

Todo píxel fuera del clip activo debe permanecer inalterado por la instrucción en ejecución.

---

## 11. Pila de estado

### 11.1 Definición

La pila de estado permite guardar y restaurar contextos gráficos.

### 11.2 Contenido de cada entrada

Cada entrada debe contener, como mínimo:

- transformación activa,
- clip activo.

### 11.3 `PUSH_STATE`

Inserta una copia completa del estado gráfico actual.

### 11.4 `POP_STATE`

Restaura el último estado guardado.

### 11.5 Error de subdesbordamiento

Ejecutar `POP_STATE` con pila vacía debe tratarse como error semántico fatal en v0.1.

---

## 12. Recursos auxiliares

### 12.1 Paleta

Si el archivo usa paleta, el renderizador debe cargarla completa antes de ejecutar el programa principal.

Toda referencia de color indexado debe resolverse contra esta paleta.

### 12.2 Símbolos

Los símbolos deben cargarse como fragmentos de instrucciones reutilizables asociados a su `SymbolId`.

### 12.3 Patrones

Los patrones deben cargarse como fragmentos reutilizables con su geometría propia y su `PatternId`.

---

## 13. Modelo de color

### 13.1 Espacio base

En v0.1, el modelo base es **RGBA8**.

### 13.2 Resolución de color

Cada instrucción obtiene su color mediante una de dos rutas:

- color directo RGBA8,
- o índice de paleta resuelto a RGBA8.

### 13.3 Alfa

Si el archivo o instrucción usa alfa, el renderizador debe preservar el canal alfa durante la rasterización.

### 13.4 Mezcla

En v0.1, el modelo de mezcla normativo para escritura sobre el canvas debe considerarse **alpha compositing estándar tipo source-over**.

En términos conceptuales:

```text
out = src over dst
```

Esto aplica a toda operación que escriba color en el canvas, salvo instrucciones futuras que definan otra política.

---

## 14. Orden general de aplicación de una instrucción gráfica

Para toda instrucción que dibuje sobre el canvas, la máquina debe seguir conceptualmente este orden:

1. Leer parámetros
2. Resolver color o colores
3. Construir la geometría base
4. Aplicar transformación activa
5. Intersectar con clip activo
6. Rasterizar cobertura
7. Mezclar el resultado sobre el canvas

Esto asegura consistencia semántica entre primitivas.

---

## 15. Ejecución del stream principal

### 15.1 Naturaleza secuencial

La ejecución del `CODE` principal es estrictamente secuencial.

### 15.2 Terminación

La ejecución termina al encontrar la instrucción `END`.

### 15.3 Instrucciones posteriores

Si existen bytes posteriores a `END` dentro del stream principal, el archivo debe considerarse inválido en v0.1.

---

## 16. Ejecución de símbolos

### 16.1 Definición

Un símbolo es un fragmento de instrucciones reutilizable.

### 16.2 Invocación

`DRAW_SYMBOL(symbol_id)` ejecuta el stream del símbolo identificado usando:

- el canvas actual,
- el estado gráfico actual,
- y el contexto de recursos ya cargado.

### 16.3 Alcance del estado

El símbolo se ejecuta dentro del contexto gráfico activo en el momento de la invocación.

### 16.4 Recomendación práctica

Una implementación puede ejecutar un símbolo como una llamada de subprograma gráfica interna.

### 16.5 Restricción

Las referencias recursivas circulares entre símbolos están prohibidas en v0.1.

---

## 17. Ejecución de patrones

### 17.1 Definición

Un patrón representa una unidad visual repetible.

### 17.2 Invocación

`DRAW_PATTERN(pattern_id, region)` debe rasterizar el patrón dentro de la región objetivo indicada por la instrucción.

### 17.3 Semántica base

La semántica mínima de v0.1 es:

- el patrón define una celda base,
- la instrucción de dibujo especifica una región destino,
- el patrón se repite hasta cubrir dicha región,
- el dibujo final queda recortado a la región indicada y al clip activo.

### 17.4 Restricción

Toda repetición debe ser finita y completamente determinista.

---

## 18. Ejecución procedural mínima

### 18.1 `FILL_NOISE`

La instrucción `FILL_NOISE` genera contenido visual dentro de una región usando una función procedural controlada.

### 18.2 Determinismo

El resultado debe depender exclusivamente de:

- región,
- semilla,
- tipo de ruido,
- escala,
- intensidad,
- y reglas del perfil.

### 18.3 Prohibición de variabilidad externa

El resultado no puede depender de:

- tiempo del sistema,
- hardware específico,
- semilla aleatoria implícita,
- ni fuentes externas no declaradas.

---

## 19. Rasterización de primitivas

La máquina de renderizado de SIC v0.1 define la semántica funcional de las primitivas, aunque permite libertad razonable en el algoritmo raster interno siempre que no rompa el resultado esperado.

---

## 20. Rasterización de `CLEAR`

### 20.1 Semántica

`CLEAR` asigna un color uniforme a todo el canvas base.

### 20.2 Efecto sobre estado

No modifica transformación, clip ni pila.

---

## 21. Rasterización de `FILL_RECT`

### 21.1 Geometría

Construye un rectángulo a partir de `(x, y, w, h)`.

### 21.2 Restricciones

- `w > 0`
- `h > 0`

### 21.3 Aplicación

La figura debe transformarse, recortarse y rasterizarse sobre el canvas.

---

## 22. Rasterización de `FILL_ROUND_RECT`

### 22.1 Geometría

Construye un rectángulo con esquinas redondeadas uniformemente según `radius`.

### 22.2 Restricciones

`radius` no debe exceder los límites geométricos válidos de la figura.

### 22.3 Aplicación

Debe renderizarse como una figura cerrada sólida, no como suma de bordes independientes.

---

## 23. Rasterización de `FILL_CIRCLE`

### 23.1 Geometría

Construye un disco definido por centro y radio.

### 23.2 Restricción

`r > 0`

---

## 24. Rasterización de `FILL_ELLIPSE`

### 24.1 Geometría

Construye una elipse cerrada usando `rx` y `ry`.

### 24.2 Restricciones

- `rx > 0`
- `ry > 0`

---

## 25. Rasterización de `FILL_POLYGON`

### 25.1 Geometría

Construye una figura poligonal cerrada a partir de los vértices.

### 25.2 Restricción

Debe haber al menos tres vértices.

### 25.3 Regla de relleno

En v0.1, el renderizador debe usar una regla de relleno consistente y determinista. Se recomienda una única política fija por implementación compatible.

---

## 26. Rasterización de `STROKE_RECT`

### 26.1 Geometría

Dibuja el contorno de un rectángulo con grosor uniforme.

### 26.2 Restricción

`thickness > 0`

### 26.3 Interpretación

El borde debe entenderse como una región con área, no como una línea ideal sin grosor.

---

## 27. Rasterización de `STROKE_CIRCLE`

### 27.1 Geometría

Dibuja el anillo correspondiente al borde de un círculo.

### 27.2 Restricciones

- `r > 0`
- `thickness > 0`

---

## 28. Rasterización de `FILL_LINEAR_GRADIENT`

### 28.1 Geometría

Define una región rectangular de aplicación.

### 28.2 Campo de color

Cada punto de la región obtiene su color a partir de la interpolación lineal entre `color0` y `color1` según su proyección sobre el eje definido por `(x0, y0)` y `(x1, y1)`.

### 28.3 Caso degenerado

Si ambos puntos del eje coinciden, el renderizador debe degradar el resultado a color uniforme usando `color0` o una política equivalente consistente documentada.

---

## 29. Rasterización de `FILL_RADIAL_GRADIENT`

### 29.1 Geometría

Define una región rectangular de aplicación.

### 29.2 Campo de color

Cada punto de la región obtiene su color en función de su distancia radial al centro `(cx, cy)` respecto al radio `r`.

### 29.3 Caso degenerado

Si `r <= 0`, la instrucción es inválida y no debe ejecutarse.

---

## 30. Rasterización de `SET_CLIP_RECT`

### 30.1 Semántica

Actualiza el clip activo.

### 30.2 Aplicación de transformación

La geometría del clip debe interpretarse dentro del espacio actual de transformación, de forma coherente con el resto de primitivas.

### 30.3 Persistencia

El clip permanece activo hasta que otra instrucción lo reemplace o un `POP_STATE` restaure un estado previo.

---

## 31. Rasterización de `TRANSLATE`, `SCALE` y `ROTATE`

Estas instrucciones no escriben directamente sobre el canvas. Su función es modificar la transformación activa para afectar la interpretación de instrucciones posteriores.

---

## 32. Antialiasing

### 32.1 Estatus en v0.1

El antialiasing no es obligatorio como técnica específica en v0.1.

### 32.2 Requisito de consistencia

Si una implementación usa antialiasing, debe hacerlo de forma estable y coherente. No debe introducir ruido no determinista.

### 32.3 Recomendación

Para facilitar prototipos iniciales, una primera implementación puede operar sin antialiasing sofisticado siempre que respete la semántica geométrica general.

---

## 33. Política de errores

### 33.1 Error estructural

Cualquier error estructural detectado antes de ejecutar el programa debe abortar el render.

### 33.2 Error semántico fatal

Los siguientes casos deben abortar el render en v0.1:

- `POP_STATE` con pila vacía,
- referencia a símbolo inexistente,
- referencia a patrón inexistente,
- índice de paleta fuera de rango,
- dimensiones inválidas,
- radios o espesores inválidos,
- valores de enum no definidos,
- detección de referencia circular prohibida,
- flujo sin `END`,
- o aparición de valores no finitos.

### 33.3 Error recuperable

En v0.1 no se definen errores recuperables normativos. La política base es fallar de forma explícita ante inconsistencias.

---

## 34. Profundidad máxima y protección contra abuso

La máquina de renderizado debe protegerse contra archivos maliciosos o defectuosos.

Se recomienda imponer límites internos razonables a:

- profundidad de invocación de símbolos,
- profundidad de anidamiento de pila,
- cantidad total de instrucciones ejecutadas,
- y tamaño acumulado de expansión de patrones.

Estos límites no cambian la semántica ideal del archivo, pero protegen a la implementación real.

---

## 35. Determinismo normativo

Dos implementaciones compatibles de SIC v0.1 deben coincidir, al menos, en lo siguiente:

- interpretación del header,
- estructura de chunks,
- resolución de recursos,
- orden de ejecución,
- política de transformación,
- política de clipping,
- composición source-over,
- y reglas generales de invalidez.

Puede existir pequeña diferencia visual menor si los algoritmos internos de rasterización difieren ligeramente, pero dicha variación no debe alterar la semántica global del resultado.

---

## 36. Pseudoflujo de referencia

El siguiente pseudoflujo resume el comportamiento esperado de la máquina:

```text
cargar archivo
validar estructura
cargar paleta
cargar símbolos
cargar patrones
crear canvas
estado <- estado_inicial

para cada instrucción del CODE:
    ejecutar(instrucción, estado, canvas, recursos)

verificar terminación correcta
devolver canvas
```

Y la ejecución de una instrucción gráfica puede resumirse así:

```text
resolver parámetros
resolver color
construir figura
aplicar transformación
aplicar clip
rasterizar cobertura
mezclar sobre canvas
```

---

## 37. Perfil mínimo implementable del renderer

Una primera implementación compatible y útil puede soportar solamente:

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
- `END`

Con:

- paleta opcional,
- símbolos precargados,
- mezcla source-over,
- sin necesidad de soporte inicial para patrones o ruido procedural.

Ese perfil ya permite demostrar la viabilidad completa del paradigma SIC.

---

## 38. Relación con otros documentos

Este documento depende conceptualmente de:

1. **SIC — Especificación General**
2. **SIC — Modelo Matemático y Teórico**
3. **SIC — Conjunto de Instrucciones (ISA) v0.1**
4. **SIC — Especificación del Formato `.sic` v0.1**

Y sirve como base para:

- renderizadores reales,
- validadores semánticos,
- test suites de conformidad,
- y compiladores que necesiten conocer el comportamiento final de la ejecución.

---

## 39. Conclusión general

La máquina de renderizado de SIC v0.1 formaliza el paso que convierte una descripción estructural en una imagen visible. Su función no es improvisar ni “interpretar libremente” el archivo, sino ejecutar con disciplina un conjunto finito de instrucciones sobre un entorno bien definido.

Este documento establece esa disciplina: fases, estado, canvas, orden de aplicación, mezcla, clipping, transformaciones, ejecución de símbolos y manejo de errores. Gracias a ello, SIC deja de ser solo una idea de representación y se convierte en un sistema ejecutable con semántica concreta.

---

## 40. Resumen ejecutivo

La máquina de renderizado de SIC v0.1 recibe un archivo `.sic`, valida su estructura, carga recursos auxiliares, crea un canvas base y ejecuta secuencialmente el programa principal manteniendo un estado gráfico compuesto por transformación, clip y pila. Las primitivas se rasterizan aplicando primero transformación, luego clipping y finalmente mezcla `source-over` sobre el canvas.

El modelo es determinista, finito y compatible con una implementación realista desde etapas tempranas. Esto permite construir renderizadores, pruebas de conformidad y herramientas de compilación sobre una base técnica clara.

# SIC — Conjunto de Instrucciones (ISA) v0.1

**Estado:** Borrador técnico inicial  
**Nombre oficial del proyecto:** SIC — *Sucesión Image Codec*  
**Documento:** Conjunto de Instrucciones (ISA)  
**Versión del documento:** 0.1  
**Idioma base:** Español  

---

## 1. Propósito del documento

Este documento define el **Conjunto de Instrucciones (ISA)** de **SIC v0.1**. Su objetivo es establecer, de manera formal y consistente, cuáles son las operaciones gráficas válidas dentro del sistema, cómo deben interpretarse, qué parámetros aceptan y qué comportamiento deben producir.

La ISA de SIC constituye el núcleo operativo del formato. Todo archivo SIC válido debe poder expresarse como una secuencia finita de instrucciones pertenecientes a este conjunto o a perfiles compatibles derivados de él.

Este documento no fija todavía el diseño binario definitivo del archivo `.sic`; se concentra en la **semántica abstracta** de las instrucciones. La serialización concreta será definida por la especificación del formato.

---

## 2. Alcance de la ISA v0.1

La ISA v0.1 está pensada como un conjunto inicial, compacto y controlado de instrucciones capaces de describir imágenes estructuradas mediante:

- rellenos sólidos,
- formas geométricas básicas,
- gradientes simples,
- reutilización de símbolos,
- transformaciones controladas,
- recorte rectangular,
- y un bloque procedural mínimo y determinista.

No es objetivo de esta versión cubrir la totalidad de operaciones gráficas concebibles. La prioridad es disponer de un conjunto:

- suficientemente expresivo para validar el paradigma,
- suficientemente acotado para facilitar implementación,
- suficientemente claro para permitir renderización determinista,
- y suficientemente estable para convertirse en base de evolución futura.

---

## 3. Principios rectores de la ISA

La ISA de SIC debe cumplir los siguientes principios:

### 3.1 Determinismo

Toda instrucción válida debe producir un efecto gráfico totalmente determinista bajo los mismos datos de entrada, estado gráfico y reglas de ejecución.

### 3.2 Acotamiento

Las instrucciones deben pertenecer a un dominio controlado. SIC v0.1 no admite ejecución arbitraria, expresiones abiertas ni bucles de propósito general.

### 3.3 Declaratividad

Las instrucciones deben describir acciones gráficas o transformaciones del estado visual, no lógica libre de programación.

### 3.4 Serializabilidad

Cada instrucción debe poder representarse de forma compacta, inequívoca y versionable dentro del formato `.sic`.

### 3.5 Componibilidad

Las instrucciones deben poder combinarse en secuencias para producir resultados visuales más complejos sin perder claridad semántica.

---

## 4. Modelo general de ejecución

Una imagen SIC se obtiene ejecutando secuencialmente una lista ordenada de instrucciones sobre un **canvas** y un **estado gráfico**.

Formalmente, si se define un programa SIC como:

\[
P = (I_1, I_2, \dots, I_n)
\]

entonces su ejecución puede entenderse como una sucesión de transformaciones de estado:

\[
S_0 \xrightarrow{I_1} S_1 \xrightarrow{I_2} S_2 \xrightarrow{I_3} \dots \xrightarrow{I_n} S_n
\]

Donde cada estado \(S_k\) contiene, como mínimo:

- el canvas actual,
- la transformación activa,
- la región de recorte activa,
- la pila de estado gráfico,
- y cualquier configuración global definida por el perfil.

La imagen final es el contenido rasterizado del canvas tras ejecutar la secuencia completa.

---

## 5. Categorías de instrucciones

Para fines de organización y diseño, la ISA v0.1 se divide en los siguientes grupos:

1. **Control del programa**
2. **Operaciones de canvas**
3. **Primitivas sólidas**
4. **Primitivas de contorno**
5. **Gradientes**
6. **Reutilización estructural**
7. **Transformaciones y estado gráfico**
8. **Clipping**
9. **Procedural mínimo**

---

## 6. Tipos de datos abstractos

Antes de definir las instrucciones, se fijan los tipos abstractos de datos que la ISA utiliza.

### 6.1 `Scalar`

Valor numérico escalar. Dependiendo del perfil y del formato, podrá codificarse como entero, flotante o valor cuantizado.

### 6.2 `Coord`

Valor de coordenada en el espacio del canvas. En SIC v0.1, conceptualmente puede interpretarse como:

- coordenada absoluta en píxeles, o
- coordenada normalizada respecto al canvas.

La forma concreta deberá ser fijada por la especificación del formato o por el perfil activo.

### 6.3 `Color`

Valor de color con soporte conceptual para canal alfa. Podrá representarse de forma directa o mediante índice de paleta.

### 6.4 `Point2D`

Par ordenado \((x, y)\) de coordenadas.

### 6.5 `Rect`

Región rectangular definida, como mínimo, por posición y tamaño.

### 6.6 `Transform2D`

Transformación geométrica activa aplicada sobre primitivas posteriores. En v0.1 se asume composición afín simple mediante traslación, escala y rotación.

### 6.7 `PatternId`

Identificador de patrón reutilizable.

### 6.8 `SymbolId`

Identificador de símbolo reutilizable.

### 6.9 `NoiseSeed`

Semilla determinista para generación procedural simple.

---

## 7. Convenciones semánticas generales

### 7.1 Orden de dibujo

Las instrucciones se ejecutan en el orden en que aparecen. Si varias instrucciones afectan la misma región del canvas, la última instrucción ejecutada prevalece visualmente en los píxeles afectados, salvo que una operación de mezcla distinta sea definida explícitamente por versiones futuras.

### 7.2 Transformación activa

Toda primitiva geométrica se interpreta bajo la transformación activa en el momento de su ejecución.

### 7.3 Clipping activo

Toda primitiva está sujeta a la región de recorte activa. Ningún píxel fuera de dicha región debe verse afectado por la instrucción.

### 7.4 Estado inicial

Antes de ejecutar la primera instrucción, el sistema debe partir de un estado gráfico inicial bien definido, con:

- transformación identidad,
- sin clip adicional al canvas,
- pila vacía,
- canvas creado según el header del archivo.

### 7.5 Validez estructural

Toda instrucción debe ser semánticamente válida en el contexto en que aparece. El uso de referencias no definidas, parámetros fuera de rango o secuencias imposibles invalida el programa.

---

## 8. Tabla preliminar de opcodes abstractos

La siguiente tabla asigna identificadores abstractos a las instrucciones de SIC v0.1. La codificación binaria final podrá conservar estos valores o mapearlos según la especificación del formato.

| Opcode abstracto | Nombre oficial |
|------------------|----------------|
| `0x00` | `END` |
| `0x01` | `CLEAR` |
| `0x02` | `FILL_RECT` |
| `0x03` | `FILL_ROUND_RECT` |
| `0x04` | `FILL_CIRCLE` |
| `0x05` | `FILL_ELLIPSE` |
| `0x06` | `FILL_POLYGON` |
| `0x07` | `STROKE_RECT` |
| `0x08` | `STROKE_CIRCLE` |
| `0x09` | `FILL_LINEAR_GRADIENT` |
| `0x0A` | `FILL_RADIAL_GRADIENT` |
| `0x0B` | `DEFINE_PATTERN` |
| `0x0C` | `DRAW_PATTERN` |
| `0x0D` | `DEFINE_SYMBOL` |
| `0x0E` | `DRAW_SYMBOL` |
| `0x0F` | `PUSH_STATE` |
| `0x10` | `POP_STATE` |
| `0x11` | `TRANSLATE` |
| `0x12` | `SCALE` |
| `0x13` | `ROTATE` |
| `0x14` | `SET_CLIP_RECT` |
| `0x15` | `FILL_NOISE` |

---

## 9. Especificación individual de instrucciones

A continuación se define la semántica abstracta de cada instrucción.

---

### 9.1 `END`

**Categoría:** Control del programa  
**Propósito:** Marca el final lógico del programa SIC.

#### Semántica
Finaliza la lectura y ejecución del flujo de instrucciones. Ninguna instrucción posterior debe ser interpretada como parte del programa activo.

#### Parámetros
Ninguno.

#### Restricciones
- Debe existir exactamente un final lógico del programa.
- Las implementaciones pueden ignorar bytes posteriores si la especificación del formato así lo permite, o tratarlos como error si el perfil exige consistencia estricta.

---

### 9.2 `CLEAR`

**Categoría:** Operaciones de canvas  
**Propósito:** Rellenar completamente el canvas con un color uniforme.

#### Parámetros abstractos
- `color: Color`

#### Semántica
Asigna el color indicado a todos los píxeles del canvas dentro de su extensión total, independientemente del contenido previo.

#### Observaciones
- `CLEAR` puede utilizarse para inicializar fondos.
- Su efecto no debe depender del clip activo; se considera una operación global sobre el canvas base, salvo que un perfil futuro indique lo contrario.

---

### 9.3 `FILL_RECT`

**Categoría:** Primitivas sólidas  
**Propósito:** Dibujar un rectángulo sólido.

#### Parámetros abstractos
- `x: Coord`
- `y: Coord`
- `w: Scalar`
- `h: Scalar`
- `color: Color`

#### Semántica
Rellena la región rectangular definida por posición y tamaño con el color indicado.

#### Restricciones
- `w > 0`
- `h > 0`

#### Comentario
Es una de las primitivas fundamentales de SIC debido a su alto valor expresivo en interfaces y assets estructurados.

---

### 9.4 `FILL_ROUND_RECT`

**Categoría:** Primitivas sólidas  
**Propósito:** Dibujar un rectángulo sólido con esquinas redondeadas.

#### Parámetros abstractos
- `x: Coord`
- `y: Coord`
- `w: Scalar`
- `h: Scalar`
- `radius: Scalar`
- `color: Color`

#### Semántica
Rellena una figura rectangular cuyo contorno incorpora redondeo uniforme en las esquinas.

#### Restricciones
- `w > 0`
- `h > 0`
- `radius >= 0`
- `radius` no debe exceder el límite geométrico razonable de la figura.

#### Comentario
Esta instrucción tiene valor estratégico para UI moderna, paneles, botones y tarjetas.

---

### 9.5 `FILL_CIRCLE`

**Categoría:** Primitivas sólidas  
**Propósito:** Dibujar un círculo sólido.

#### Parámetros abstractos
- `cx: Coord`
- `cy: Coord`
- `r: Scalar`
- `color: Color`

#### Semántica
Rellena la región circular centrada en \((cx, cy)\) con radio `r`.

#### Restricciones
- `r > 0`

---

### 9.6 `FILL_ELLIPSE`

**Categoría:** Primitivas sólidas  
**Propósito:** Dibujar una elipse sólida.

#### Parámetros abstractos
- `cx: Coord`
- `cy: Coord`
- `rx: Scalar`
- `ry: Scalar`
- `color: Color`

#### Semántica
Rellena la región elíptica definida por un centro y dos radios.

#### Restricciones
- `rx > 0`
- `ry > 0`

---

### 9.7 `FILL_POLYGON`

**Categoría:** Primitivas sólidas  
**Propósito:** Dibujar un polígono sólido.

#### Parámetros abstractos
- `points: List<Point2D>`
- `color: Color`

#### Semántica
Rellena la región delimitada por la secuencia cerrada de vértices provista.

#### Restricciones
- Deben existir al menos 3 vértices.
- La regla de relleno exacta debe definirse uniformemente por la implementación del perfil. En v0.1 se recomienda una regla consistente de relleno no ambigua.

#### Comentario
Proporciona flexibilidad para representar formas que no se reducen cómodamente a rectángulos o círculos.

---

### 9.8 `STROKE_RECT`

**Categoría:** Primitivas de contorno  
**Propósito:** Dibujar el contorno de un rectángulo.

#### Parámetros abstractos
- `x: Coord`
- `y: Coord`
- `w: Scalar`
- `h: Scalar`
- `thickness: Scalar`
- `color: Color`

#### Semántica
Dibuja exclusivamente el borde del rectángulo indicado, con un grosor uniforme.

#### Restricciones
- `w > 0`
- `h > 0`
- `thickness > 0`

---

### 9.9 `STROKE_CIRCLE`

**Categoría:** Primitivas de contorno  
**Propósito:** Dibujar el contorno de un círculo.

#### Parámetros abstractos
- `cx: Coord`
- `cy: Coord`
- `r: Scalar`
- `thickness: Scalar`
- `color: Color`

#### Semántica
Dibuja únicamente el borde del círculo con grosor uniforme.

#### Restricciones
- `r > 0`
- `thickness > 0`

---

### 9.10 `FILL_LINEAR_GRADIENT`

**Categoría:** Gradientes  
**Propósito:** Rellenar una región con un gradiente lineal.

#### Parámetros abstractos
- `region: Rect`
- `x0: Coord`
- `y0: Coord`
- `x1: Coord`
- `y1: Coord`
- `color0: Color`
- `color1: Color`

#### Semántica
Rellena la región indicada interpolando el color entre dos puntos de referencia sobre un eje lineal.

#### Restricciones
- La región debe ser válida.
- El gradiente debe definirse de forma determinista incluso si ambos puntos coinciden. El manejo exacto de este caso deberá definirse por el perfil; se recomienda degradar a color uniforme.

#### Comentario
Permite reemplazar gran cantidad de variación de píxel por una descripción funcional compacta.

---

### 9.11 `FILL_RADIAL_GRADIENT`

**Categoría:** Gradientes  
**Propósito:** Rellenar una región con un gradiente radial.

#### Parámetros abstractos
- `region: Rect`
- `cx: Coord`
- `cy: Coord`
- `r: Scalar`
- `color0: Color`
- `color1: Color`

#### Semántica
Rellena la región indicada interpolando el color en función de la distancia radial respecto a un centro.

#### Restricciones
- `r > 0`
- La región debe ser válida.

---

### 9.12 `DEFINE_PATTERN`

**Categoría:** Reutilización estructural  
**Propósito:** Declarar un patrón reutilizable.

#### Parámetros abstractos
- `pattern_id: PatternId`
- `content: ProgramFragment`
- `bounds: Rect` o equivalente conceptual

#### Semántica
Define un patrón gráfico reutilizable que podrá invocarse posteriormente por identificador.

#### Restricciones
- `pattern_id` debe ser único en el ámbito del programa.
- El contenido del patrón debe ser finito y semánticamente válido.

#### Comentario
Un patrón está orientado a repetición espacial de una unidad visual compacta.

---

### 9.13 `DRAW_PATTERN`

**Categoría:** Reutilización estructural  
**Propósito:** Dibujar un patrón previamente definido.

#### Parámetros abstractos
- `pattern_id: PatternId`
- `region: Rect` o posición/área de aplicación
- parámetros opcionales de repetición según el perfil

#### Semántica
Rasteriza el patrón identificado dentro de la región o contexto especificado.

#### Restricciones
- El patrón referenciado debe haber sido definido previamente.

---

### 9.14 `DEFINE_SYMBOL`

**Categoría:** Reutilización estructural  
**Propósito:** Declarar un símbolo reutilizable.

#### Parámetros abstractos
- `symbol_id: SymbolId`
- `content: ProgramFragment`
- `bounds: Rect` o equivalente conceptual

#### Semántica
Define una secuencia reutilizable de instrucciones que puede invocarse posteriormente en distintas posiciones o bajo distintas transformaciones.

#### Restricciones
- `symbol_id` debe ser único en el ámbito del programa.
- El contenido del símbolo debe ser finito y válido.

#### Comentario
A diferencia de `DEFINE_PATTERN`, el símbolo está orientado a composición modular, no necesariamente a repetición periódica.

---

### 9.15 `DRAW_SYMBOL`

**Categoría:** Reutilización estructural  
**Propósito:** Instanciar un símbolo previamente definido.

#### Parámetros abstractos
- `symbol_id: SymbolId`
- parámetros de ubicación y/o transformación contextual

#### Semántica
Ejecuta el contenido del símbolo identificado dentro del estado gráfico actual.

#### Restricciones
- El símbolo debe existir antes de su uso.

---

### 9.16 `PUSH_STATE`

**Categoría:** Transformaciones y estado gráfico  
**Propósito:** Guardar el estado gráfico actual en la pila.

#### Parámetros
Ninguno.

#### Semántica
Inserta una copia del estado gráfico activo en la pila de estados.

#### Comentario
Permite aplicar transformaciones o clips locales sin alterar permanentemente el contexto exterior.

---

### 9.17 `POP_STATE`

**Categoría:** Transformaciones y estado gráfico  
**Propósito:** Restaurar el estado gráfico más reciente desde la pila.

#### Parámetros
Ninguno.

#### Semántica
Extrae y activa el último estado previamente almacenado por `PUSH_STATE`.

#### Restricciones
- No puede ejecutarse sobre una pila vacía.

---

### 9.18 `TRANSLATE`

**Categoría:** Transformaciones y estado gráfico  
**Propósito:** Aplicar una traslación al estado gráfico actual.

#### Parámetros abstractos
- `dx: Scalar`
- `dy: Scalar`

#### Semántica
Compone una traslación con la transformación activa, afectando a las primitivas posteriores.

---

### 9.19 `SCALE`

**Categoría:** Transformaciones y estado gráfico  
**Propósito:** Aplicar un escalado al estado gráfico actual.

#### Parámetros abstractos
- `sx: Scalar`
- `sy: Scalar`

#### Semántica
Compone una transformación de escala con la transformación activa.

#### Restricciones
- `sx != 0`
- `sy != 0`

---

### 9.20 `ROTATE`

**Categoría:** Transformaciones y estado gráfico  
**Propósito:** Aplicar una rotación al estado gráfico actual.

#### Parámetros abstractos
- `angle: Scalar`

#### Semántica
Compone una rotación con la transformación activa. La unidad angular concreta deberá fijarse por el perfil o la especificación del formato.

---

### 9.21 `SET_CLIP_RECT`

**Categoría:** Clipping  
**Propósito:** Establecer una nueva región de recorte rectangular.

#### Parámetros abstractos
- `x: Coord`
- `y: Coord`
- `w: Scalar`
- `h: Scalar`

#### Semántica
Define un clip rectangular activo que restringe el área efectiva de dibujo de las instrucciones posteriores.

#### Restricciones
- `w > 0`
- `h > 0`

#### Comentario
El clip permanece activo hasta ser reemplazado o hasta restaurarse un estado anterior mediante `POP_STATE`.

---

### 9.22 `FILL_NOISE`

**Categoría:** Procedural mínimo  
**Propósito:** Rellenar una región con ruido procedural determinista.

#### Parámetros abstractos
- `region: Rect`
- `seed: NoiseSeed`
- `noise_type: Enum`
- `scale: Scalar`
- `intensity: Scalar`
- parámetros adicionales controlados por perfil

#### Semántica
Rellena la región indicada utilizando una función procedural de ruido completamente determinista en función de la semilla y los parámetros declarados.

#### Restricciones
- El conjunto de tipos de ruido admitido debe ser cerrado y documentado por el perfil.
- No se permite ejecución procedural abierta ni expresiones arbitrarias.

#### Comentario
Esta instrucción abre la puerta a texturas ligeras, grano controlado y efectos generables sin convertir SIC en un lenguaje general.

---

## 10. Estado gráfico formal mínimo

Para interpretar correctamente la ISA v0.1, se define un estado gráfico mínimo compuesto por:

1. **Transformación activa**: inicialmente identidad.
2. **Clip activo**: inicialmente coincidente con el canvas completo.
3. **Pila de estado**: inicialmente vacía.
4. **Contexto de definiciones**: tablas de símbolos y patrones definidos durante la lectura del programa.

Toda implementación compatible debe preservar la coherencia de estos elementos.

---

## 11. Reglas de validez semántica del programa

Un programa SIC v0.1 se considera semánticamente válido si cumple, al menos, con lo siguiente:

1. Todas sus instrucciones pertenecen a la ISA admitida por el perfil activo.
2. Todos los identificadores de símbolo y patrón usados fueron definidos previamente.
3. Ninguna instrucción viola restricciones geométricas básicas.
4. Ninguna operación de pila genera subdesbordamiento.
5. Toda estructura anidada o fragmento reutilizable es finito y válido.
6. El programa tiene terminación bien definida.

---

## 12. Errores semánticos típicos

Se consideran errores semánticos representativos:

- usar un `SymbolId` inexistente,
- usar un `PatternId` inexistente,
- ejecutar `POP_STATE` sin `PUSH_STATE` correspondiente,
- declarar dimensiones negativas o nulas donde no están permitidas,
- definir dos símbolos con el mismo identificador,
- generar referencias circulares prohibidas si el perfil no las admite,
- usar parámetros proceduralmente inválidos.

La política exacta de manejo de errores será establecida por la máquina de ejecución y la especificación del formato.

---

## 13. Recomendaciones de diseño para perfiles derivados

Los perfiles futuros de SIC deben procurar:

- mantener la compatibilidad conceptual con esta ISA,
- extender instrucciones de forma controlada,
- evitar introducir semánticas ambiguas,
- preservar el determinismo,
- y documentar con claridad toda instrucción nueva o modificada.

No toda ampliación de expresividad es una mejora. En SIC, una ISA excesivamente rica puede perjudicar compresión, validación y rendimiento.

---

## 14. Núcleo mínimo recomendado para implementación inicial

Aunque la ISA v0.1 incluye un conjunto relativamente amplio, el núcleo mínimo recomendado para una primera implementación práctica es el siguiente:

- `END`
- `CLEAR`
- `FILL_RECT`
- `FILL_ROUND_RECT`
- `FILL_CIRCLE`
- `FILL_POLYGON`
- `FILL_LINEAR_GRADIENT`
- `DEFINE_SYMBOL`
- `DRAW_SYMBOL`
- `PUSH_STATE`
- `POP_STATE`
- `TRANSLATE`
- `SCALE`
- `SET_CLIP_RECT`

Este subconjunto permite construir demostraciones reales del paradigma sin cargar prematuramente la complejidad total del sistema.

---

## 15. Ejemplo abstracto de programa SIC

El siguiente ejemplo muestra un programa conceptual que construye un botón visual simple:

```text
CLEAR color=#111111
FILL_ROUND_RECT x=0.15 y=0.35 w=0.70 h=0.20 radius=0.04 color=#7C3AED
FILL_LINEAR_GRADIENT region=(0.15,0.35,0.70,0.20) x0=0.15 y0=0.35 x1=0.15 y1=0.55 color0=#A78BFA80 color1=#00000000
FILL_CIRCLE cx=0.28 cy=0.45 r=0.04 color=#FFFFFF
END
```

Este ejemplo no depende de una codificación binaria concreta; solo ilustra la capacidad descriptiva abstracta de la ISA.

---

## 16. Relación con documentos posteriores

Esta ISA debe complementarse con documentos adicionales que definan:

1. la serialización binaria exacta de cada instrucción,
2. la estructura del archivo `.sic`,
3. las reglas completas de la máquina de renderizado,
4. los perfiles mínimos de implementación,
5. y las extensiones futuras del sistema.

La ISA por sí sola no basta para implementar el formato final, pero sí fija el contrato semántico sobre el que todo lo demás deberá construirse.

---

## 17. Conclusión general

La ISA de SIC v0.1 formaliza el conjunto inicial de operaciones sobre las cuales puede describirse una imagen estructurada dentro del sistema. Su diseño busca equilibrar expresividad, compacidad, determinismo y control.

Este conjunto de instrucciones no intenta convertir SIC en un lenguaje gráfico universal ni en un motor arbitrario de ejecución. Su propósito es mucho más preciso: proporcionar una base técnica robusta para representar imágenes mediante una sucesión finita de operaciones visuales serializables.

Si esta base se preserva correctamente, SIC podrá evolucionar sin perder su identidad: compresión por representación estructural, no por complejidad indiscriminada.

---

## 18. Resumen ejecutivo

SIC v0.1 define una ISA compuesta por instrucciones de control, primitivas geométricas, gradientes, reutilización estructural, transformaciones, clipping y procedural mínimo. Todas las instrucciones deben ser deterministas, finitas, serializables y compatibles con un modelo declarativo acotado.

Esta ISA constituye el contrato semántico inicial del sistema y servirá como base para la especificación del formato `.sic`, la máquina de renderizado y los perfiles implementables posteriores.


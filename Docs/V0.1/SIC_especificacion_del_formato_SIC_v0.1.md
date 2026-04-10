# SIC — Especificación del Formato `.sic` v0.1

**Estado:** Borrador técnico inicial  
**Nombre oficial del proyecto:** SIC — *Sucesión Image Codec*  
**Documento:** Especificación del Formato `.sic`  
**Versión del documento:** 0.1  
**Idioma base:** Español  

---

## 1. Propósito del documento

Este documento define la estructura formal del archivo **`.sic`** para la versión **v0.1** del proyecto SIC. Su objetivo es fijar un contrato de serialización binaria claro, consistente y suficientemente simple para permitir:

- almacenamiento de imágenes SIC,
- validación estructural,
- lectura por una máquina de ejecución,
- escritura por compiladores o herramientas,
- y evolución futura sin romper la identidad del sistema.

Esta especificación se concentra en el **formato binario del archivo**, no en la motivación general del proyecto ni en el detalle semántico completo de las instrucciones, los cuales se encuentran definidos en documentos complementarios.

---

## 2. Alcance del formato v0.1

La versión v0.1 del formato `.sic` busca un equilibrio entre claridad e implementabilidad. No intenta resolver todavía todos los posibles problemas de compacidad extrema ni todas las variantes de codificación numérica; su prioridad es establecer una base sólida y operable.

Por ello, esta versión define:

- un **header fijo**,
- un modelo de **contenedor por chunks**,
- un **stream principal de instrucciones**,
- chunks dedicados a **paleta**, **símbolos** y **patrones**,
- reglas de validación básica,
- y una codificación binaria uniforme basada principalmente en **IEEE 754 Float32**, enteros sin signo y campos reservados para crecimiento futuro.

La cuantización agresiva y las codificaciones más compactas podrán añadirse en perfiles o versiones posteriores.

---

## 3. Principios de diseño del formato

El formato `.sic` v0.1 debe respetar los siguientes principios:

### 3.1 Claridad estructural

El archivo debe poder inspeccionarse y validarse por bloques lógicos bien delimitados.

### 3.2 Determinismo de lectura

Dada una secuencia válida de bytes, dos lectores compatibles deben reconstruir la misma estructura lógica del archivo.

### 3.3 Extensibilidad controlada

El formato debe poder crecer sin introducir ambigüedad. Los bloques desconocidos deben ser saltables cuando su naturaleza lo permita.

### 3.4 Compatibilidad con la ISA

La estructura del archivo debe ser coherente con la ISA de SIC, aunque puede introducir decisiones de serialización específicas para simplificar implementación.

### 3.5 Implementación realista

La v0.1 prioriza un diseño binario implementable antes que una compresión micro-optimizada en cada byte.

---

## 4. Visión general del archivo

Un archivo `.sic` v0.1 tiene la siguiente forma general:

```text
[Header fijo]
[Chunk 1]
[Chunk 2]
...
[Chunk N]
```

Cada archivo contiene:

1. un header fijo de tamaño constante,
2. una secuencia ordenada de chunks,
3. exactamente un chunk principal de código (`CODE`),
4. y cero o más chunks auxiliares como metadatos, paleta, símbolos o patrones.

---

## 5. Convenciones binarias globales

### 5.1 Endianness

Todos los valores multibyte en v0.1 se almacenan en **little-endian**.

### 5.2 Codificación de texto

Cuando un chunk contenga texto o metadatos legibles, se usará **UTF-8** sin BOM.

### 5.3 Números en punto flotante

Todos los valores geométricos numéricos del formato base v0.1 se codifican como **IEEE 754 Float32 little-endian**.

### 5.4 Espacio geométrico

En v0.1, las coordenadas y magnitudes geométricas se interpretan en **espacio continuo del canvas**, medido en unidades del propio canvas.

Esto implica que:

- `x`, `y`, `w`, `h`, `r`, `rx`, `ry`, `thickness`, `dx`, `dy` y demás magnitudes geométricas se almacenan como `Float32`,
- el origen lógico del canvas es `(0, 0)`,
- y el espacio visible base del canvas está definido por el ancho y alto declarados en el header.

### 5.5 Reglas sobre números no finitos

Ningún campo `Float32` puede contener:

- `NaN`,
- `+Infinity`,
- `-Infinity`.

Si aparecen, el archivo debe considerarse inválido.

### 5.6 Padding

No existe padding implícito entre campos, instrucciones o chunks. Todo byte reservado debe aparecer explícitamente en la especificación.

---

## 6. Header fijo del archivo

El archivo inicia siempre con un header fijo de **24 bytes**.

### 6.1 Estructura del header

| Offset | Tamaño | Tipo | Nombre | Descripción |
|--------|--------|------|--------|-------------|
| 0 | 4 | ASCII | `Magic` | Debe ser `SIC0` |
| 4 | 1 | `u8` | `VersionMajor` | Versión mayor del formato |
| 5 | 1 | `u8` | `VersionMinor` | Versión menor del formato |
| 6 | 1 | `u8` | `Endianness` | `1` = little-endian |
| 7 | 1 | `u8` | `HeaderSize` | Tamaño del header en bytes; en v0.1 debe ser `24` |
| 8 | 4 | `u32` | `CanvasWidth` | Ancho base del canvas |
| 12 | 4 | `u32` | `CanvasHeight` | Alto base del canvas |
| 16 | 4 | `u32` | `GlobalFlags` | Banderas globales del archivo |
| 20 | 4 | `u32` | `Reserved` | Debe ser `0` en v0.1 |

### 6.2 Restricciones del header

- `Magic` debe ser exactamente `SIC0`.
- `VersionMajor = 0`
- `VersionMinor = 1`
- `Endianness = 1`
- `HeaderSize = 24`
- `CanvasWidth > 0`
- `CanvasHeight > 0`
- `Reserved = 0`

---

## 7. Banderas globales del archivo

El campo `GlobalFlags` usa el siguiente mapa de bits para v0.1:

| Bit | Nombre | Significado |
|-----|--------|-------------|
| 0 | `USES_ALPHA` | El archivo usa canal alfa en al menos una operación o paleta |
| 1 | `USES_PALETTE` | El archivo usa paleta indexada y requiere chunk `PLTE` |
| 2 | `HAS_SYMBOLS` | El archivo contiene al menos un chunk `SYMB` |
| 3 | `HAS_PATTERNS` | El archivo contiene al menos un chunk `PATT` |
| 4 | `HAS_NOISE` | El archivo usa `FILL_NOISE` |
| 5 | `STRICT_MODE` | Se solicita validación estricta de consistencia |
| 6-31 | Reservado | Deben estar en `0` en v0.1 |

Estas banderas son informativas y ayudan a validación rápida, pero no sustituyen la inspección estructural real del archivo.

---

## 8. Modelo de chunks

Después del header, el archivo se compone de una secuencia de chunks.

Cada chunk tiene un encabezado de **16 bytes** seguido por su payload.

### 8.1 Estructura del header de chunk

| Offset relativo | Tamaño | Tipo | Nombre | Descripción |
|-----------------|--------|------|--------|-------------|
| 0 | 4 | ASCII | `ChunkType` | Tipo de chunk |
| 4 | 4 | `u32` | `ChunkLength` | Longitud del payload en bytes |
| 8 | 2 | `u16` | `ChunkFlags` | Banderas del chunk |
| 10 | 2 | `u16` | `Reserved` | Debe ser `0` en v0.1 |
| 12 | 4 | `u32` | `ChunkCrc32` | CRC32 opcional del payload; `0` si no se usa |

### 8.2 Reglas generales de chunk

- `ChunkLength` describe únicamente el tamaño del payload.
- El tamaño total de un chunk es `16 + ChunkLength`.
- `Reserved` debe ser `0`.
- Si `ChunkCrc32 = 0`, el CRC se considera ausente.
- Si `ChunkCrc32 != 0`, el lector puede verificar integridad del payload.

### 8.3 Banderas del chunk

En v0.1 se define el siguiente significado para `ChunkFlags`:

| Bit | Nombre | Significado |
|-----|--------|-------------|
| 0 | `CRITICAL` | Si el lector no reconoce el chunk, debe fallar |
| 1 | `COMPRESSED_PAYLOAD` | Reservado para versiones futuras; en v0.1 debe ser `0` |
| 2-15 | Reservado | Deben ser `0` en v0.1 |

---

## 9. Tipos de chunk definidos en v0.1

| Tipo | Nombre | Obligatorio | Descripción |
|------|--------|-------------|-------------|
| `META` | Metadata | No | Metadatos UTF-8 en JSON |
| `PLTE` | Palette | Condicional | Paleta de colores indexados |
| `SYMB` | Symbol | No | Definición de símbolo reutilizable |
| `PATT` | Pattern | No | Definición de patrón reutilizable |
| `CODE` | Main Code | Sí | Stream principal de instrucciones |

### 9.1 Reglas de orden recomendadas

Para simplificar implementación y validación, el orden recomendado de los chunks es:

1. `META` opcional  
2. `PLTE` opcional  
3. cero o más `SYMB`  
4. cero o más `PATT`  
5. `CODE` obligatorio  

### 9.2 Reglas de orden normativas

En v0.1 se exige:

- `CODE` debe existir exactamente una vez.
- `PLTE`, si existe, debe aparecer antes de cualquier chunk que dependa de la paleta.
- Todo `SYMB` o `PATT` referenciado por el código principal debe haber sido definido antes del chunk `CODE`.
- Los chunks desconocidos no críticos pueden ser omitidos por el lector.
- Los chunks desconocidos críticos invalidan el archivo.

---

## 10. Chunk `META`

### 10.1 Propósito

Permite adjuntar metadatos legibles y auxiliares sin afectar la semántica visual del archivo.

### 10.2 Tipo

`ChunkType = META`

### 10.3 Payload

El payload completo de `META` es un bloque **UTF-8** que representa un objeto **JSON**.

Ejemplo conceptual:

```json
{
  "title": "Botón primario",
  "author": "SIC Compiler",
  "source": "ui_button.png"
}
```

### 10.4 Reglas

- `META` es opcional.
- El contenido no afecta la rasterización.
- Un lector puede ignorar este chunk sin perder la capacidad de renderizar la imagen.

---

## 11. Chunk `PLTE`

### 11.1 Propósito

Define una paleta indexada de colores para instrucciones que operan con referencias de color en lugar de RGBA directo.

### 11.2 Tipo

`ChunkType = PLTE`

### 11.3 Payload

| Offset relativo | Tamaño | Tipo | Nombre |
|-----------------|--------|------|--------|
| 0 | 2 | `u16` | `PaletteCount` |
| 2 | 2 | `u16` | `Reserved` |
| 4 | `PaletteCount * 4` | `RGBA8[]` | Entradas de paleta |

Cada entrada de paleta ocupa 4 bytes:

```text
[R][G][B][A]
```

### 11.4 Reglas

- `PaletteCount > 0`
- `Reserved = 0`
- Si `USES_PALETTE` está activo, `PLTE` es obligatorio.
- Cada referencia de color en el archivo será un índice `u16` sobre esta paleta.
- Un índice fuera de rango invalida el archivo.

---

## 12. Chunk `SYMB`

### 12.1 Propósito

Define un símbolo reutilizable serializado a nivel de contenedor. En el formato `.sic` v0.1, esta es la realización binaria de la idea abstracta de `DEFINE_SYMBOL`.

### 12.2 Tipo

`ChunkType = SYMB`

### 12.3 Payload

| Offset relativo | Tamaño | Tipo | Nombre |
|-----------------|--------|------|--------|
| 0 | 2 | `u16` | `SymbolId` |
| 2 | 2 | `u16` | `LocalFlags` |
| 4 | 4 | `f32` | `BoundsX` |
| 8 | 4 | `f32` | `BoundsY` |
| 12 | 4 | `f32` | `BoundsW` |
| 16 | 4 | `f32` | `BoundsH` |
| 20 | 4 | `u32` | `StreamLength` |
| 24 | `StreamLength` | bytes | `InstructionStream` |

### 12.4 Reglas

- `SymbolId` debe ser único en todo el archivo.
- `LocalFlags` debe ser `0` en v0.1.
- `BoundsW >= 0`
- `BoundsH >= 0`
- `InstructionStream` contiene una secuencia de instrucciones codificadas según esta especificación.
- Dentro de `SYMB`, la instrucción `END` está prohibida.
- Las referencias circulares entre símbolos deben considerarse inválidas en v0.1.

### 12.5 Observación

Un símbolo puede ser instanciado por la instrucción `DRAW_SYMBOL`. La ubicación final del símbolo la determina el estado gráfico activo, no el chunk por sí solo.

---

## 13. Chunk `PATT`

### 13.1 Propósito

Define un patrón reutilizable serializado a nivel de contenedor. En el formato `.sic` v0.1, esta es la realización binaria de la idea abstracta de `DEFINE_PATTERN`.

### 13.2 Tipo

`ChunkType = PATT`

### 13.3 Payload

| Offset relativo | Tamaño | Tipo | Nombre |
|-----------------|--------|------|--------|
| 0 | 2 | `u16` | `PatternId` |
| 2 | 2 | `u16` | `LocalFlags` |
| 4 | 4 | `f32` | `TileWidth` |
| 8 | 4 | `f32` | `TileHeight` |
| 12 | 4 | `u32` | `StreamLength` |
| 16 | `StreamLength` | bytes | `InstructionStream` |

### 13.4 Reglas

- `PatternId` debe ser único en todo el archivo.
- `LocalFlags` debe ser `0` en v0.1.
- `TileWidth > 0`
- `TileHeight > 0`
- El stream interno no puede contener `END`.
- Un patrón puede referenciar símbolos definidos previamente.
- Las referencias circulares entre patrones o entre patrón y símbolo se consideran inválidas si impiden una expansión finita y determinista.

---

## 14. Chunk `CODE`

### 14.1 Propósito

Contiene el programa principal SIC que, al ejecutarse, produce la imagen final del archivo.

### 14.2 Tipo

`ChunkType = CODE`

### 14.3 Payload

El payload completo de `CODE` es un `InstructionStream`.

### 14.4 Reglas

- Debe existir exactamente un chunk `CODE`.
- El stream debe contener exactamente una instrucción terminal `END`.
- `END` debe ser la última instrucción lógica del stream.
- No deben existir bytes sobrantes después de `END` dentro del payload.
- `DEFINE_SYMBOL` y `DEFINE_PATTERN` no se serializan como instrucciones ordinarias dentro de `CODE` en v0.1; sus equivalentes se representan mediante chunks `SYMB` y `PATT`.

---

## 15. Stream de instrucciones

Un `InstructionStream` es una secuencia continua de instrucciones binarias.

Cada instrucción tiene un encabezado de 4 bytes seguido por un payload variable.

### 15.1 Estructura de instrucción

| Offset relativo | Tamaño | Tipo | Nombre |
|-----------------|--------|------|--------|
| 0 | 1 | `u8` | `Opcode` |
| 1 | 1 | `u8` | `InstrFlags` |
| 2 | 2 | `u16` | `PayloadLength` |
| 4 | `PayloadLength` | bytes | `Payload` |

### 15.2 Reglas generales

- `PayloadLength` puede ser `0`.
- El tamaño total de una instrucción es `4 + PayloadLength`.
- Las instrucciones deben estar contiguas, sin padding implícito.
- Si el `Opcode` no pertenece a la ISA admitida por el perfil, el archivo es inválido.
- `InstrFlags` debe ser `0` salvo cuando una instrucción específica use bits definidos por una versión o perfil compatible.

---

## 16. Abstracción `ColorField`

Muchas instrucciones requieren un color. En v0.1, su serialización depende de `USES_PALETTE`.

### 16.1 Si `USES_PALETTE = 0`

El color se almacena como **RGBA8 directo**:

| Tamaño | Tipo |
|--------|------|
| 4 | `u8[4]` |

Orden: `R`, `G`, `B`, `A`.

### 16.2 Si `USES_PALETTE = 1`

El color se almacena como índice:

| Tamaño | Tipo |
|--------|------|
| 2 | `u16` |

El valor representa un índice dentro de `PLTE`.

---

## 17. Serialización concreta de instrucciones v0.1

Las instrucciones del formato base v0.1 usan `Float32` para sus parámetros geométricos, salvo identificadores y enums.

A continuación se define el payload exacto de cada instrucción emitible en el formato.

---

### 17.1 `END` (`0x00`)

**PayloadLength:** `0`

**Payload:** ninguno

---

### 17.2 `CLEAR` (`0x01`)

**Payload:** `ColorField`

---

### 17.3 `FILL_RECT` (`0x02`)

**Payload:**
- `x: f32`
- `y: f32`
- `w: f32`
- `h: f32`
- `color: ColorField`

---

### 17.4 `FILL_ROUND_RECT` (`0x03`)

**Payload:**
- `x: f32`
- `y: f32`
- `w: f32`
- `h: f32`
- `radius: f32`
- `color: ColorField`

---

### 17.5 `FILL_CIRCLE` (`0x04`)

**Payload:**
- `cx: f32`
- `cy: f32`
- `r: f32`
- `color: ColorField`

---

### 17.6 `FILL_ELLIPSE` (`0x05`)

**Payload:**
- `cx: f32`
- `cy: f32`
- `rx: f32`
- `ry: f32`
- `color: ColorField`

---

### 17.7 `FILL_POLYGON` (`0x06`)

**Payload:**
- `vertex_count: u16`
- `reserved: u16` = `0`
- `points: vertex_count * (f32 x, f32 y)`
- `color: ColorField`

**Restricción:** `vertex_count >= 3`

---

### 17.8 `STROKE_RECT` (`0x07`)

**Payload:**
- `x: f32`
- `y: f32`
- `w: f32`
- `h: f32`
- `thickness: f32`
- `color: ColorField`

---

### 17.9 `STROKE_CIRCLE` (`0x08`)

**Payload:**
- `cx: f32`
- `cy: f32`
- `r: f32`
- `thickness: f32`
- `color: ColorField`

---

### 17.10 `FILL_LINEAR_GRADIENT` (`0x09`)

**Payload:**
- `region_x: f32`
- `region_y: f32`
- `region_w: f32`
- `region_h: f32`
- `x0: f32`
- `y0: f32`
- `x1: f32`
- `y1: f32`
- `color0: ColorField`
- `color1: ColorField`

---

### 17.11 `FILL_RADIAL_GRADIENT` (`0x0A`)

**Payload:**
- `region_x: f32`
- `region_y: f32`
- `region_w: f32`
- `region_h: f32`
- `cx: f32`
- `cy: f32`
- `r: f32`
- `color0: ColorField`
- `color1: ColorField`

---

### 17.12 `DEFINE_PATTERN` (`0x0B`)

No se serializa como instrucción ordinaria en `.sic` v0.1. Su equivalente estructural es el chunk `PATT`.

**Uso en stream:** prohibido

---

### 17.13 `DRAW_PATTERN` (`0x0C`)

**Payload:**
- `pattern_id: u16`
- `reserved: u16` = `0`
- `region_x: f32`
- `region_y: f32`
- `region_w: f32`
- `region_h: f32`

---

### 17.14 `DEFINE_SYMBOL` (`0x0D`)

No se serializa como instrucción ordinaria en `.sic` v0.1. Su equivalente estructural es el chunk `SYMB`.

**Uso en stream:** prohibido

---

### 17.15 `DRAW_SYMBOL` (`0x0E`)

**Payload:**
- `symbol_id: u16`
- `reserved: u16` = `0`

La posición y escala del símbolo resultan del estado gráfico activo.

---

### 17.16 `PUSH_STATE` (`0x0F`)

**PayloadLength:** `0`

---

### 17.17 `POP_STATE` (`0x10`)

**PayloadLength:** `0`

---

### 17.18 `TRANSLATE` (`0x11`)

**Payload:**
- `dx: f32`
- `dy: f32`

---

### 17.19 `SCALE` (`0x12`)

**Payload:**
- `sx: f32`
- `sy: f32`

---

### 17.20 `ROTATE` (`0x13`)

**Payload:**
- `angle_degrees: f32`

En v0.1, el ángulo se expresa en **grados**.

---

### 17.21 `SET_CLIP_RECT` (`0x14`)

**Payload:**
- `x: f32`
- `y: f32`
- `w: f32`
- `h: f32`

---

### 17.22 `FILL_NOISE` (`0x15`)

**Payload:**
- `region_x: f32`
- `region_y: f32`
- `region_w: f32`
- `region_h: f32`
- `seed: u32`
- `noise_type: u8`
- `reserved0: u8` = `0`
- `reserved1: u8` = `0`
- `reserved2: u8` = `0`
- `scale: f32`
- `intensity: f32`

### 17.22.1 Valores válidos de `noise_type` en v0.1

| Valor | Nombre |
|-------|--------|
| `0` | `VALUE_NOISE` |
| `1` | `GRAIN_NOISE` |

Otros valores están reservados y hacen inválido el archivo en v0.1.

---

## 18. Decisión de serialización sobre símbolos y patrones

Aunque la ISA abstracta contempla `DEFINE_SYMBOL` y `DEFINE_PATTERN` como instrucciones, el formato `.sic` v0.1 opta por serializarlas a nivel de contenedor mediante chunks `SYMB` y `PATT`.

Esta decisión tiene varios beneficios:

- simplifica el parseo del stream principal,
- separa definiciones de uso,
- facilita validación temprana,
- ayuda a deduplicación estructural,
- y mantiene limpio el modelo del archivo desde la primera versión.

Por tanto:

- `DEFINE_SYMBOL` y `DEFINE_PATTERN` son conceptos semánticos válidos,
- pero en la serialización v0.1 se materializan como chunks dedicados,
- mientras que `DRAW_SYMBOL` y `DRAW_PATTERN` sí permanecen como instrucciones del stream.

---

## 19. Reglas de validez estructural del archivo

Un archivo `.sic` v0.1 se considera estructuralmente válido si cumple, como mínimo, con lo siguiente:

1. El header es correcto.
2. Todos los chunks tienen tamaño coherente.
3. Existe exactamente un chunk `CODE`.
4. Si `USES_PALETTE = 1`, existe exactamente un chunk `PLTE`.
5. No hay identificadores duplicados entre símbolos del mismo tipo.
6. No hay identificadores duplicados entre patrones del mismo tipo.
7. Todo `DRAW_SYMBOL` referencia un `SymbolId` existente.
8. Todo `DRAW_PATTERN` referencia un `PatternId` existente.
9. Todas las instrucciones tienen `PayloadLength` coherente con su opcode y modo de color.
10. Los streams internos de `SYMB` y `PATT` no contienen `END`.
11. El stream `CODE` contiene exactamente un `END` terminal.
12. No existen números flotantes no finitos.
13. No existen referencias circulares no resolubles.
14. Los campos reservados valen `0`.

---

## 20. Reglas semánticas mínimas de validación

Además de la validez estructural, el lector debe considerar inválido un archivo si detecta:

- ancho o alto del canvas igual a cero,
- índices de paleta fuera de rango,
- radios negativos donde no correspondan,
- espesores no positivos en instrucciones de contorno,
- `POP_STATE` sobre pila vacía,
- valores de enum no definidos,
- o cualquier combinación de parámetros que viole la ISA vigente.

---

## 21. Política de compatibilidad hacia adelante

### 21.1 Chunks desconocidos

- Si un chunk desconocido tiene `CRITICAL = 0`, puede ser omitido.
- Si un chunk desconocido tiene `CRITICAL = 1`, el lector debe fallar.

### 21.2 Instrucciones desconocidas

En v0.1, una instrucción desconocida dentro de un stream invalida el archivo.

### 21.3 Campos reservados

Los campos reservados permiten crecimiento futuro. En v0.1 deben ser `0`. Un lector estricto puede fallar si detecta otro valor.

---

## 22. Ejemplo conceptual de estructura de archivo

Un archivo sencillo podría verse así:

```text
Header:
  Magic = SIC0
  Version = 0.1
  Canvas = 512 x 512
  GlobalFlags = USES_ALPHA | HAS_SYMBOLS

Chunks:
  META
  SYMB (symbol_id = 1)
  CODE
```

Y dentro de `CODE`:

```text
CLEAR
PUSH_STATE
TRANSLATE
DRAW_SYMBOL (1)
POP_STATE
END
```

---

## 23. Ejemplo conceptual de serialización de una instrucción

Ejemplo conceptual para una instrucción `PUSH_STATE`:

```text
Opcode       = 0x0F
InstrFlags   = 0x00
PayloadLength= 0x0000
Payload      = <vacío>
```

Ejemplo conceptual para `DRAW_SYMBOL` con `symbol_id = 7`:

```text
Opcode       = 0x0E
InstrFlags   = 0x00
PayloadLength= 0x0004
Payload:
  symbol_id  = 0x0007
  reserved   = 0x0000
```

---

## 24. Perfil práctico mínimo del formato

Una primera implementación funcional del formato puede soportar únicamente:

- `META` opcional
- `PLTE` opcional
- `SYMB` opcional
- `CODE` obligatorio

y dentro de `CODE`:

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

Ese subconjunto ya permite probar el paradigma sin bloquear la evolución futura del formato.

---

## 25. Conclusión general

La especificación `.sic` v0.1 define un contenedor binario limpio, extensible y coherente con la filosofía de SIC. Su diseño por header fijo y chunks permite separar el código principal de los recursos auxiliares, mientras que el stream de instrucciones mantiene la idea central de la imagen como sucesión finita de operaciones visuales.

La elección de `Float32` como base geométrica en esta versión no pretende ser la solución final de compacidad extrema, sino una decisión deliberada para asegurar claridad, implementabilidad y estabilidad temprana. Una vez consolidado el formato, futuras versiones podrán introducir codificaciones más densas sin sacrificar la estructura conceptual aquí definida.

---

## 26. Resumen ejecutivo

El formato `.sic` v0.1 se compone de un header fijo de 24 bytes y una secuencia de chunks. El chunk `CODE` contiene el programa principal; `PLTE`, `SYMB` y `PATT` almacenan recursos auxiliares. Cada instrucción se serializa como `opcode + flags + payload_length + payload`, usando `Float32` para geometría y `RGBA8` o índices de paleta para color.

Esta especificación establece la primera base concreta y operable del archivo SIC, suficientemente limpia para implementar lectores, renderizadores y compiladores iniciales.

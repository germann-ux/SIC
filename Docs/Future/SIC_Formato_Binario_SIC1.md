# Diseño normativo del contenedor binario SIC1

**Estado:** contrato implementable aprobado, aún sin parser/serializer. Todos los enteros son little-endian, sin padding implícito. `offset` y `length` cuentan bytes desde inicio del archivo y se validan con aritmética comprobada de 64 bits.

## 1. Header y directorio

Magic nuevo `SIC1`; no es extensión de `SIC0`.

### Header fijo (32 bytes)

| Off | Bytes | Campo | Regla |
|---:|---:|---|---|
| 0 | 4 | magic | ASCII `SIC1` |
| 4 | 1 | major | `1` |
| 5 | 1 | minor | `0` inicialmente |
| 6 | 1 | endian | `1` little-endian |
| 7 | 1 | headerWords | `8` (unidades de 4 bytes) |
| 8 | 4 | width | `1..65535` |
| 12 | 4 | height | `1..65535`; `width*height<=268435456` |
| 16 | 4 | flags | bits conocidos; resto cero |
| 20 | 4 | chunkCount | `1..1024` |
| 24 | 8 | fileLength | igual a bytes disponibles, máximo `1 GiB` |

Inmediatamente siguen `chunkCount` entradas de directorio, 32 bytes cada una:

| Off local | Bytes | Campo | Regla |
|---:|---:|---|---|
| 0 | 4 | type | ASCII |
| 4 | 2 | chunkVersion | versión del payload |
| 6 | 2 | flags | bit0 critical; demás definidos o cero |
| 8 | 8 | offset | múltiplo de 8, después del directorio |
| 16 | 8 | length | payload, sin incluir padding |
| 24 | 4 | crc32c | Castagnoli sobre payload |
| 28 | 4 | reserved | cero |

Payloads aparecen en el mismo orden del directorio, no se solapan, y se alinean a 8 con bytes cero. No hay huecos adicionales. Orden canónico: `CAPS`, `PARM?`, `EXPR?`, `TRAD?`, `RAST?`, `APPL`, `FIDP`, y luego chunks no críticos por `(type,version,payload)`; cada crítico conocido aparece máximo una vez y `CAPS/APPL/FIDP` exactamente una. Un tipo crítico desconocido se rechaza. Un no crítico desconocido puede ignorarse solo si su flag critical=0 y no es referenciado.

## 2. Convenciones de tablas

Todo chunk tabular comienza `count:u32, recordBytes:u32`. Records fijos siguen inmediatamente y blobs variables después. `recordBytes` debe igualar la versión. IDs son índices `u32` base cero en su propia tabla; `0xffffffff` significa null solo donde se indica. No se usan IDs elegidos por usuario. Strings no participan en semántica v1.

Longitudes variables usan `u32 byteLength` seguido exactamente por bytes. Cantidad×tamaño y offset+length se comprueban antes de asignar. Campos reservados son cero. Q32.32 se codifica `i64`; Q0.16 se codifica `u16`.

## 3. Chunks

### `CAPS` v1

`operationSet:u16=1`, `numericProfile:u16=1`, `samplingProfile:u16=1`, `blendProfile:u16=1`, seguidos de máximos declarados `nodes:u32`, `depth:u16`, `parameters:u16`, `resources:u32`, `applications:u32`, `workPerPixel:u32`, `workPerImage:u64`, `memoryBytes:u64`. No pueden exceder máximos normativos; el validador usa los declarados como límites del artefacto.

### `PARM` v1

Records de 16 bytes: `type:u8`, `lanes:u8`, `flags:u16=0`, `valueOffset:u32`, `valueLength:u32`, `reserved:u32=0`. El blob usa la codificación canónica del tipo (Scalar 8, Bool 1, Vec2 16, Color 8, Alpha/Mask 2). `valueOffset` es relativo al blob. Valores idénticos se internan y records se ordenan por `(type,valueBytes)`.

### `EXPR` v1

Cabecera: `expressionCount:u32`, `nodeCount:u32`, `constantCount:u32`, `inputRefCount:u32`. Luego:

- expresión (24 bytes): `firstNode:u32,nodeCount:u32,rootLocal:u32,outputType:u8,flags:u8=0,maxDepth:u16,staticWork:u32,reserved:u32=0`;
- constante (16 bytes, mismo descriptor que PARM sin flags semánticos), ordenada por bytes;
- nodo (24 bytes): `operationId:u16,outputType:u8,arity:u8,firstInput:u32,immediateKind:u8,flags:u8=0,reserved0:u16=0,immediateIndex:u32,staticWork:u32,reserved1:u32=0`;
- input ref (8 bytes): `kind:u8,expectedType:u8,reserved:u16=0,index:u32`.

`rootLocal < nodeCount`; los índices Node son locales a la expresión y menores al consumidor. `immediateIndex` referencia constante/parameter según `immediateKind`, o es `0xffffffff`. Expresiones se ordenan por bytes canónicos del DAG; aplicaciones las referencian por índice resultante.

### `TRAD` v1

Tabla de recursos tradicionales. Record 24 bytes: `kind:u16,version:u16,flags:u32,payloadOffset:u32,payloadLength:u32,staticWork:u32,reserved:u32=0`. Kinds mínimos: rect, roundedRect, circle, polygon-evenOdd, linearGradient, symbolScene y tiledPattern. Cada payload tiene layout versionado derivado de Exact Core, pero usa Q32.32/IDs SIC1. Recursos se ordenan `(kind,payloadBytes)` y símbolos solo pueden referir recursos de índice menor; recursión es inválida.

### `RAST` v1

Record 32 bytes: `kind:u8` (`RGBA8` o `Mask8`), `sampling:u8=nearest`, `flags:u16=0`, `width:u32,height:u32,stride:u32,dataOffset:u32,dataLength:u64,reserved:u32=0`. Stride es exactamente `width*channels`, datos row-major sin compresión v1, orden por `(kind,width,height,dataBytes)`.

### `APPL` v1

Cabecera estándar y records de 128 bytes, ordenados por `applicationId` implícito. Cada record contiene:

- `boundsX,boundsY,boundsW,boundsH:i64` Q32.32 (32 bytes);
- transform afín local→canvas `m11,m12,m21,m22,dx,dy:i64` (48);
- cuatro source descriptors de 8 bytes: geometry, paint, alpha, mask; cada uno `kind:u8,outputType:u8,flags:u16,index:u32` (32);
- `clipApplication:u32` (`0xffffffff` o índice anterior), `coverageRule:u8`, `blend:u8=sourceOver`, `familyHint:u8`, `flags:u8=0`, `parameterSetBase:u32`, `parameterSetCount:u16`, `subdivisions:u16` (16).

`source kind` distingue none/literal/traditional/expression/raster. Tipos deben corresponder al slot. `familyHint` es informativo y no altera ejecución. Bounds positivos; transformación invertible; referencias válidas. Una lista con fuentes de familias distintas es híbrida sin opcode especial.

### `FIDP` v1

`mode:u8` (`0 Exact`, `1 BoundedLossy`), `metricSet:u8=1`, `flags:u16=0`, `maxChannelError:u8`, tres reservados cero, `maxDifferingPixels:u64`, `maxSquaredError:u64`, `sourceRgbaSha256:32 bytes`. Exact exige todos los límites cero. BoundedLossy exige al menos uno no cero y todos son cotas simultáneas.

## 4. Serialización determinista

Un writer DEBE: validar el modelo; internar valores/recursos por bytes; canonicalizar DAG; ordenar tablas; reescribir referencias; emitir chunks en orden; calcular offsets y padding cero; emitir menor versión capaz; calcular CRC32C; y fijar fileLength. Dos modelos semánticamente equivalentes en forma canónica producen bytes idénticos. No se preservan orden de diccionario, NaN (no representable), metadatos no canónicos ni IDs del productor.

Un parser no acepta representaciones alternativas: duplicados no internados, orden incorrecto, padding/reserved no cero, referencias no canónicas o bytes sobrantes son errores aunque fueran interpretables.

## 5. Errores y límites defensivos

Antes de asignar: comprobar header completo, fileLength, tamaño de directorio, límites de chunks, suma comprobada, alineación, orden/no solape y CRC. Después, comprobar cabeceras de tabla, recordBytes, offsets internos, cardinalidades y consumo exacto. Truncamiento en cualquier campo es `Format.Truncated`; exceso/borde aritmético `Format.LengthOverflow`; CRC `Format.Integrity`; orden `Format.NonCanonical`.

Máximos normativos: archivo 1 GiB, 1024 chunks, 65535 recursos totales, 16384 expresiones, 65536 nodos, 16384 parámetros, 65536 aplicaciones y 268435456 píxeles. Perfiles operativos pueden declarar menos y rechazar limpiamente; nunca aceptar más que lo normativo.

## 6. Relación con SIC0

No se embebe `SIC0`, no se reutilizan opcodes ni se permite `FUNC` ancillary. Un importador opcional verifica SIC0 con su contrato y construye recursos/aplicaciones Traditional SIC1; después el resultado sigue el mismo serializer/validador/runtime. El mapeo no garantiza igualdad de bytes, solo raster exacto cuando sea representable. SIC0 permanece identificable por magic y sus readers no deben interpretar SIC1.

## 7. Ejemplo representativo (estructural)

Un icono híbrido puede contener: `TRAD[0]=linearGradient`, `EXPR[0]=circle SDF`, `RAST[0]=RGBA8 badge`; `APPL[0]` pinta fondo tradicional, `APPL[1]` usa Geometry=EXPR0 y Paint=literal, `APPL[2]` usa Geometry=TRAD rect y Paint=RAST0. El archivo contiene un solo `APPL`, se valida y ejecuta en un único orden. Sus IDs se derivan del orden canónico, no de nombres.

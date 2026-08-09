# SIC Exact Core v0.1

> **Estado desde 2026-08-09:** especificación de la familia de representación heredada `Exact Core/SIC0`,
> no núcleo inmutable del sistema. ADR-0003 retiró el congelamiento. Este documento sigue siendo normativo
> únicamente para interpretar artefactos `SIC0` v0.1; no restringe el contenedor unificado futuro.

## 1. Alcance y niveles

Este documento registra el perfil normativo que implementa SIC actualmente. Se distinguen:

1. **SIC teórico**: espacio de diseño y extensiones futuras descritas por la ISA amplia.
2. **SIC Exact Core v0.1**: contrato interoperable definido aquí.
3. **Implementación de referencia**: código de este repositorio que implementa el contrato.

Todo opcode o chunk descrito en otros documentos pero no enumerado aquí queda **fuera del perfil**. No debe interpretarse como una capacidad disponible.

## 2. Garantías y exclusiones

Exact Core opera sobre un canvas canónico `RGBA8`, con ejecución secuencial acotada y reconstrucción byte-exacta. Incluye colores directos o `PLTE`, composición `source-over`, traslación, escala, clipping rectangular, símbolos y patrones.

No incluye antialiasing, aproximación perceptual, funciones dinámicas, rotación, strokes, ruido, elipses ni gradiente radial. PNG y PPM son adaptadores de entrada y salida de la implementación de referencia; no forman parte de la máquina SIC.

## 3. Formato binario canónico

Un archivo comienza con el header `SIC0` de 24 bytes, versión 0.1 y little-endian. El orden canónico de chunks es:

1. `META`, opcional y como máximo uno;
2. `PLTE`, obligatorio exactamente una vez si `USES_PALETTE` está activo;
3. `SYMB`, ordenados por identificador;
4. `PATT`, ordenados por identificador;
5. `CODE`, crítico, obligatorio y exactamente uno.

La serialización canónica incluye CRC32 de cada payload. Un lector también puede aceptar CRC cero como ausencia de comprobación. Chunks críticos desconocidos se rechazan; chunks no críticos desconocidos se ignoran. Los campos reservados son cero. `CODE` contiene exactamente un `END`, como última instrucción y sin bytes posteriores. `SYMB` y `PATT` no contienen `END`.

## 4. Instrucciones del perfil

`END`, `CLEAR`, `FILL_RECT`, `FILL_ROUND_RECT`, `FILL_CIRCLE`, `FILL_POLYGON`, `FILL_LINEAR_GRADIENT`, `DRAW_SYMBOL`, `DRAW_PATTERN`, `PUSH_STATE`, `POP_STATE`, `TRANSLATE`, `SCALE` y `SET_CLIP_RECT`.

## 5. Semántica píxel-exacta

Las coordenadas y matrices son IEEE-754 binary32. Los píxeles se prueban en su centro `(x + 0.5, y + 0.5)`. Las transformaciones se concatenan en orden de programa mediante `estado * nuevaTransformación`; para patrones, la traslación de la instancia precede a la transformación activa. Una transformación no invertible se rechaza en ejecución.

Rectángulos y regiones usan bordes izquierdo/superior inclusivos y derecho/inferior exclusivos. Los círculos incluyen puntos cuya distancia cuadrada es menor o igual al radio cuadrado. Los polígonos usan la regla **even-odd** mediante un rayo horizontal; el cruce usa la comparación estricta con la coordenada X del punto. El clipping se evalúa en coordenadas de dispositivo antes de transformar el centro a coordenadas locales.

El gradiente proyecta el centro local sobre el eje, limita `t` a `[0,1]` e interpola cada canal como `round(a + (b-a)t)`, con redondeo IEEE al entero par de .NET y saturación a `[0,255]`. Un eje degenerado produce `color0`.

La composición usa RGBA no premultiplicado y `source-over`:

```text
Ao = As + Ad(1-As)
Co = (Cs As + Cd Ad (1-As)) / Ao
```

`As` y `Ad` son canales alfa divididos por 255 en binary32. Cada canal resultante se multiplica cuando corresponde por 255, se redondea al entero par y se satura. Si `Ao <= 0`, el resultado normativo es `(0,0,0,0)`. No se aplica antialiasing ni corrección gamma.

La geometría con valores no finitos, dimensiones no positivas, radios inválidos, escalas cero, referencias inexistentes o pilas no balanceadas no es conforme y debe rechazarse antes de renderizar.

## 6. Arquitectura de compilación de referencia

El compilador estructural recibe un raster canónico, no bytes PNG. Cada pass declara aplicabilidad y puede producir un `SicProgram` completo, estimación y motivo de descarte. Los passes incorporados son `merged-rectangles`, `linear-gradient` y `tiled-pattern`.

Cada candidato aplicable se serializa, vuelve a cargar y se renderiza. Solo compite si sus bytes RGBA son idénticos al raster de entrada. El costo definitivo es el tamaño serial real, no la estimación. El reporte registra aplicabilidad, costo estimado, costo real, tiempo, verificación y motivo de descarte.

PNG es el primer frontend: decodifica PNG admitido a `RGBA8` y delega en el compilador raster. Agregar WebP, BMP o memoria externa no modifica el compilador estructural.

## 7. Selección en dos fases

La preselección calcula características estructurales sin compilar. Si el raster supera el umbral, se intenta la síntesis exacta. El árbitro posterior compara tamaños reales de PNG, SIC exacto y WebP lossless opcional. La heurística explica si se intenta SIC; el tamaño medido dicta el formato final.

## 8. Conformidad y estabilidad

Una implementación conforme debe aceptar los vectores binarios válidos, rechazar los inválidos y reproducir los resultados RGBA dorados. Debe respetar los límites operativos publicados. Cambiar el resultado de un vector dorado, el orden canónico, la semántica de una instrucción o reutilizar un opcode reservado requiere un nuevo perfil o versión.

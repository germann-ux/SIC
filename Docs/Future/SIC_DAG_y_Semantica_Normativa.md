# Contrato normativo del DAG funcional y de rasterización

## 1. Estructura y tipos

Una **expresión** es `(expressionId, outputType, nodeCount, rootNode, nodes[])`: un DAG cerrado, acíclico, inmutable y sin efectos. Un **nodo** es `(operationId, outputType, inputs[], immediate?)`. Su salida se calcula una vez por muestra a partir de sus entradas. Solo `rootNode` es la salida de la expresión; nodos no alcanzables son inválidos.

Tipos v1: `Scalar` (Q32.32 firmado), `Bool`, `Vec2`, `Color` (cuatro Q0.16 lineales no premultiplicados), `Alpha` (Q0.16), `Mask` (Q0.16) y `Geometry` (distancia Q32.32, negativa dentro). No hay conversiones implícitas salvo las señaladas en la tabla. Cada expresión tiene exactamente una salida; tuplas existen solo como tipos definidos (`Vec2`, `Color`).

Referencias de entrada, etiquetadas en binario, son: `Node(index)`, `Parameter(index)`, `Constant(index)`, `Coordinate(X|Y)`, `Canvas(Width|Height)` y, para curva, `Domain(T)`. Un nodo solo puede referir `Node(index)` con índice menor; parámetros/constantes pertenecen a la expresión. No se permite referir otra expresión: la reutilización se hace por múltiples aplicaciones del mismo `expressionId`.

`Parameter` es un valor tipado serializado y nombrado ordinalmente por su tabla; no es mutable en ejecución. `Constant` está internada en orden canónico. Coordenadas son centros/submuestras en espacio local de aplicación.

## 2. Base mínima de operaciones v1

| Grupo/operación | Firma | Semántica |
|---|---|---|
| Construcción | `vec2(S,S)->V`, `color(S,S,S,A)->C` | Construcción exacta, canales saturados al aplicar. |
| Escalar | `neg/abs(S)->S`; `add/sub/mul/min/max(S,S)->S`; `clamp(S,S,S)->S` | Q32.32; overflow inválido; min/max orden total. |
| Vector | `vadd/vsub(V,V)->V`, `scale(V,S)->V`, `dot(V,V)->S`, `length(V)->S` | Raíz cuadrada entera definida abajo. |
| Comparación | `lt/le/eq(S,S)->B`; `select(B,T,T)->T` | `T` idéntico; evaluación eager y acotada. |
| Coordenadas | `coordX/coordY/domainT()->S` | Fuentes sin entradas. |
| SDF | `circle(V center,S radius)->G`, `ellipse(V,S,S)->G`, `box(V,V)->G`, `segment(V,V,S)->G`, `line(V,V)->G` | Distancia firmada; parámetros degenerados se rechazan. |
| Curva | `quadraticBezier(V,V,V,S t)->V` | Punto paramétrico, `t∈[0,1]`. |
| Booleano geométrico | `union(G,G)->G=min`, `intersection=max`, `difference=max(a,-b)` | Borde donde distancia `<=0`. |
| Cobertura | `inside(G)->M`, `smoothCoverage(G,S)->M` | Binaria o rampa fijada; ancho positivo. |
| Color/alfa | `solid(C)->C`, `mix(C,C,S)->C`, `withAlpha(C,A)->C`, `mulAlpha(A,A)->A`, `maskAlpha(M,A)->A` | Interpolación lineal y saturación especificada. |

No hay división general, trigonometría, logaritmo, potencia, bucles, recursión, lectura externa ni aleatoriedad en v1. Una extensión que los añada debe fijar algoritmo entero y cota. `sqrt` usado por `length/SDF` es la raíz entera floor sobre el radicando escalado, con algoritmo bit-a-bit; no puede delegarse a `libm`.

## 3. Tipado, aridad, canonicalización y rechazo

La tabla de operaciones fija aridad exacta y tipos exactos. El validador DEBE rechazar: opcode desconocido crítico; aridad o tipo distinto; índice fuera de rango/futuro; ciclo; root inválido; nodo inaccesible; parámetro/constante no usado o duplicado contra la forma canónica; inmediato prohibido/faltante; dominio inválido; ID duplicado; orden no topológico; o coste superior al presupuesto.

Detección de ciclos se realiza además con coloreado blanco/gris/negro sobre todas las referencias, aunque la regla de índice ya lo impida; una arista a gris es `Semantic.Cycle`. Profundidad es el máximo de nodos en un camino incluyendo extremos.

Orden canónico: recorrido postorden desde root; empates por `(operationId, outputType, encoded operands, encoded value)` lexicográfico; subárboles estructuralmente iguales se internan; luego se renumeran para que toda entrada sea menor. La serialización debe ser idempotente. Colisiones de hash nunca sustituyen comparación byte a byte.

## 4. Aplicación funcional

Una expresión se vuelve visual solo por una fuente de `Application`:

- `GeometrySource(Expression:G)` se convierte a cobertura por `coverageRule`.
- `MaskSource(Expression:M)` multiplica cobertura.
- `PaintSource(Expression:C)` produce color por muestra.
- `AlphaSource(Expression:A)` multiplica alfa de paint.
- Una curva `Expression:V` solo puede alimentar `StrokeGeometry(width, cap, join)`.

`bounds` limita evaluación, no redefine soporte matemático. `transform` mapea local→canvas y debe ser afín invertible. Parámetros pertenecen al recurso de expresión; instancias distintas requieren `ParameterSet` distinto, validado contra tipos y cardinalidad.

## 5. Coordenadas, píxeles y muestreo

Canvas continuo: origen `(0,0)` arriba-izquierda; +X derecha, +Y abajo; pixel `(i,j)` ocupa `[i,i+1)×[j,j+1)`. Límites izquierdo/superior inclusivos y derecho/inferior exclusivos. Clipping usa la misma convención y se intersecta en espacio canvas antes de evaluar la inversa.

Perfil v1 exacto fija cuatro muestras por píxel en orden `(1/4,1/4),(3/4,1/4),(1/4,3/4),(3/4,3/4)`. Cada muestra produce cobertura Q0.16. La cobertura del píxel es `roundTiesToEven(sum/4)`. El borde SDF es interior (`distance <= 0`). Fuera de bounds/clip/canvas la cobertura es cero y el DAG no se evalúa. Raster resources usan nearest al texel cuyo dominio contiene la coordenada; fuera del recurso es transparente.

Curvas se aplanan con `subdivisionCount` serializado `1..4096`; evalúan `t=i/N` para `0..N`, en ese orden. Caps v1: butt/round; joins: bevel/round. Fill rule para paths tradicionales: even-odd. No se permite tolerancia dependiente de plataforma.

## 6. Números, color, alfa y composición

La semántica futura usa enteros fijos, no `float` del host: coordenadas/Q32.32; canales/Q0.16 (`0..65535`). Multiplicación redondea al entero par después de desplazar; suma/resta se comprueba en ancho intermedio de 128 bits. Overflow, valor fuera de dominio o transformación no invertible rechazan el artefacto antes de ejecutar. No existen NaN, infinito ni `-0` en SIC1.

RGBA8 de recursos se transforma mediante tablas normativas exhaustivas sRGB8↔linear-Q0.16 publicadas como vectores de conformidad; una implementación no usa `pow`. Composición interna es linear, premultiplicada temporalmente, en orden de aplicaciones, `source-over`:

`Ao = As + Ad*(1-As)`; `RGBpremul_o = RGBs*As + RGBpremul_d*(1-As)`.

Se mantiene Q0.16 con redondeo ties-to-even después de cada multiplicación. Al finalizar se des-premultiplica (cero si `Ao=0`), se aplica tabla linear→sRGB8 y se cuantiza ties-to-even. Paint es no premultiplicado; cobertura×mask×alpha multiplica `As`. Único blend v1: `source-over`. El orden serial es el orden alfa total; no hay reordenación aunque aplicaciones no se solapen.

Operaciones booleanas sobre `Geometry` usan SDF indicadas; sobre `Mask`: union=`max`, intersection=`mul`, difference=`a*(1-b)`, complement=`1-a`. Todos los resultados saturan `[0,1]` después del cálculo indicado.

## 7. Determinismo y errores previos

Dos runtimes conformes deben usar exactamente orden de muestras, Q formats, algoritmos, tablas, clipping y composición anteriores. Paralelismo es permitido solo si conserva resultado bit a bit y orden de aplicaciones. Antes de evaluar se rechazan todas las violaciones estructurales, de referencia, tipo, dominio, canonicalidad y presupuesto. La ejecución no contiene recuperación, epsilon implícito ni comportamiento indefinido.

# SIC — Modelo Matemático y Teórico v0.1

**Estado:** Borrador técnico fundacional  
**Proyecto:** SIC — *Sucesión Image Codec*  
**Versión del documento:** 0.1  
**Idioma base:** Español  

---

## 1. Propósito del documento

Este documento define el modelo matemático y teórico inicial de **SIC (Sucesión Image Codec)**. Su objetivo es proporcionar una base formal para comprender qué representa SIC, bajo qué principios opera y en qué condiciones puede ofrecer ventajas reales frente a representaciones raster tradicionales.

La función de este documento es servir como puente entre la **Especificación General** del proyecto y los documentos técnicos posteriores, especialmente aquellos dedicados a:

- el formato `.sic`,
- el conjunto de instrucciones,
- la máquina de ejecución,
- el compilador,
- las métricas de evaluación.

Aquí no se fija todavía la serialización binaria definitiva, pero sí se establecen los conceptos formales necesarios para diseñarla correctamente.

---

## 2. Alcance del modelo teórico

Este documento aborda los siguientes problemas conceptuales:

1. qué es una imagen desde el punto de vista formal,
2. cómo puede representarse una imagen de forma explícita o generativa,
3. qué significa que una imagen tenga estructura,
4. qué se entiende por complejidad descriptiva en el contexto de SIC,
5. en qué condiciones SIC puede reducir la carga de representación,
6. cuáles son los límites teóricos del sistema,
7. cómo se justifica el uso selectivo o híbrido de SIC.

---

## 3. Premisa fundamental

La premisa central del proyecto puede expresarse así:

> Una imagen puede ser tratada no solo como un arreglo de valores de color, sino también como el resultado de una descripción finita que, al ejecutarse sobre un dominio bidimensional, reconstruye su contenido visual.

Esta premisa no elimina el modelo raster; lo reubica. En un sistema SIC, la representación primaria puede ser una sucesión de instrucciones, mientras que la rasterización explícita aparece como una fase de materialización o salida.

---

## 4. Imagen como función discreta

### 4.1 Dominio espacial

Sea un lienzo rectangular discreto de ancho \(W\) y alto \(H\). Se define el dominio espacial de una imagen como:

\[
D = \{0,1,\dots,W-1\} \times \{0,1,\dots,H-1\}
\]

Cada elemento \((x,y) \in D\) representa una coordenada de píxel.

### 4.2 Espacio de color

Sea \(C\) el espacio de valores visuales permitidos por la representación. En su forma más simple, puede tratarse como un espacio RGBA finito:

\[
C = \{0,\dots,255\}^4
\]

aunque en formulaciones más generales puede incluir otros modelos de color, paletas indexadas o representaciones internas equivalentes.

### 4.3 Definición formal de imagen raster

Una imagen raster discreta puede modelarse como una función:

\[
I : D \rightarrow C
\]

tal que para cada coordenada \((x,y)\), la función devuelve un valor de color \(I(x,y)\).

Bajo esta perspectiva, el raster tradicional representa la imagen como la evaluación explícita de esa función sobre todos los puntos del dominio.

---

## 5. Dos paradigmas de representación

### 5.1 Representación explícita

En una representación explícita, la información visual se conserva mediante valores ya materializados para cada elemento del dominio o mediante compresión estadística de esos valores.

Conceptualmente:

\[
\text{Representación explícita} \approx \text{datos de } I(x,y)
\]

Este es el paradigma natural de los bitmaps y de los formatos que operan directamente sobre muestras de color.

### 5.2 Representación generativa o descriptiva

En una representación generativa, la imagen no se conserva principalmente como una tabla completa de muestras, sino como una descripción finita capaz de reconstruirla.

Conceptualmente:

\[
\text{Representación generativa} \approx \text{descripción de cómo obtener } I(x,y)
\]

SIC pertenece a este segundo paradigma.

---

## 6. Formalización conceptual de SIC

Sea \(P\) un programa SIC válido y sea \(\Omega\) el estado inicial de ejecución, que incluye al menos:

- dimensiones del canvas,
- parámetros iniciales del estado gráfico,
- contexto de interpretación.

Se define una función de ejecución:

\[
E(P,\Omega) = I_P
\]

donde \(I_P\) es la imagen producida por ejecutar el programa \(P\) bajo las reglas del sistema.

En consecuencia, una imagen representada mediante SIC no se define primero por una matriz de píxeles, sino por una pareja:

\[
(P,\Omega)
\]

tal que:

\[
I = E(P,\Omega)
\]

Esto significa que la imagen es entendida como el resultado de una semántica de ejecución, no únicamente como un bloque de datos visuales ya expandidos.

---

## 7. Naturaleza del programa SIC

Un programa SIC es una sucesión finita ordenada de instrucciones:

\[
P = (a_1, a_2, \dots, a_n)
\]

donde cada \(a_i\) pertenece al conjunto de instrucciones válidas del sistema.

Cada instrucción transforma el estado gráfico, el canvas o ambos, de acuerdo con una semántica formal predefinida. La ejecución se realiza en orden secuencial y debe ser determinista.

Por tanto, SIC puede verse como un sistema de descripción visual donde:

- el dominio es bidimensional,
- la ejecución es finita,
- el lenguaje es acotado,
- el resultado es una imagen.

---

## 8. Imagen exacta e imagen aproximada

No toda compilación hacia SIC tiene que preservarse de forma estrictamente exacta. Por ello conviene distinguir dos casos.

### 8.1 Representación exacta

Existe un programa \(P\) tal que:

\[
E(P,\Omega) = I
\]

Esto implica coincidencia completa entre la imagen original y la reconstruida.

### 8.2 Representación aproximada

Existe un programa \(P\) tal que:

\[
E(P,\Omega) = \hat{I}
\]

y \(\hat{I}\) es suficientemente cercana a \(I\) según una métrica de error visual o estructural.

En este caso, SIC actúa como una representación aproximada controlada.

La teoría general del sistema debe permitir ambas posibilidades, siempre que cada perfil del formato declare con claridad si admite exactitud estricta, aproximación o ambos modos.

---

## 9. Estructura visual y reducibilidad descriptiva

La idea de “estructura” es central para SIC.

Una imagen posee estructura visual cuando puede descomponerse o describirse en términos de entidades más compactas que la enumeración completa de sus valores de color. Por ejemplo:

- regiones uniformes,
- formas geométricas,
- patrones repetidos,
- simetrías,
- gradientes,
- transformaciones,
- texturas generables mediante pocos parámetros.

Desde la perspectiva del proyecto, una imagen estructurada es aquella cuya descripción útil puede ser considerablemente más breve que su expansión raster completa.

---

## 10. Complejidad descriptiva relativa a SIC

### 10.1 Definición conceptual

Para una imagen \(I\), se define la complejidad descriptiva relativa a SIC como el tamaño mínimo de un programa SIC capaz de generar esa imagen o una aproximación válida de ella, según el perfil considerado.

En forma idealizada:

\[
K_{SIC}(I) = \min \{ |P| : E(P,\Omega) = I \}
\]

donde \(|P|\) denota el costo de representación del programa bajo el formato definido.

### 10.2 Interpretación

Esta magnitud mide, de manera conceptual, qué tan compactamente puede expresarse una imagen dentro del lenguaje SIC.

No debe confundirse con una magnitud directamente computable en todos los casos. En la práctica, \(K_{SIC}(I)\) funciona como un ideal teórico que guía el diseño del compilador, del conjunto de instrucciones y de las heurísticas de optimización.

### 10.3 Relación con la complejidad algorítmica

Esta noción está emparentada con la idea de complejidad descriptiva o complejidad de Kolmogorov, pero aplicada en un contexto restringido y dependiente del lenguaje SIC. No interesa aquí la mínima descripción posible en cualquier formalismo imaginable, sino la mínima descripción **dentro del sistema SIC**.

---

## 11. Condición teórica de ventaja

Sea \(S_R(I)\) el costo de representar una imagen mediante un formato raster de referencia, y sea \(S_{SIC}(I)\) el costo de representarla mediante SIC.

La condición general de ventaja puede expresarse como:

\[
S_{SIC}(I) < S_R(I)
\]

En un modelo ideal, esto se aproxima a:

\[
K_{SIC}(I) + O_{meta} < S_R(I)
\]

donde \(O_{meta}\) representa sobrecostos inevitables del formato, como encabezados, tablas auxiliares, índices o metadatos.

En términos conceptuales:

> SIC aporta ventaja cuando la imagen admite una descripción estructural cuyo costo total es menor que el costo de conservarla como raster explícito o como raster comprimido por métodos alternativos.

---

## 12. Modelo de costo de representación

El costo total de una representación SIC puede pensarse, de manera abstracta, como:

\[
S_{SIC} = S_H + S_T + S_P
\]

donde:

- \(S_H\): costo del encabezado,
- \(S_T\): costo de tablas auxiliares, paletas, símbolos o patrones,
- \(S_P\): costo del programa de instrucciones.

A su vez, \(S_P\) puede modelarse como:

\[
S_P = \sum_{i=1}^{n} s(a_i)
\]

donde \(s(a_i)\) es el costo serializado de la instrucción \(a_i\).

Esta formulación muestra algo importante: SIC no “elimina datos”, sino que intenta redistribuirlos en una estructura más breve.

---

## 13. Costo de reconstrucción

Toda mejora de representación debe analizarse junto con el costo de reconstrucción.

Sea \(T_{render}(P)\) el tiempo requerido para ejecutar un programa SIC y producir una imagen raster final. Entonces la eficiencia real del sistema no depende únicamente de minimizar \(S_{SIC}\), sino de equilibrar al menos dos magnitudes:

- costo de almacenamiento o transmisión,
- costo de reconstrucción.

Este equilibrio puede expresarse conceptualmente como una optimización multiobjetivo:

\[
\min \big(S_{SIC}, T_{render}\big)
\]

sujeta a restricciones de fidelidad y determinismo.

De aquí se desprende un principio importante:

> SIC puede reducir el tamaño de una representación, pero ese beneficio no es gratuito; se intercambia, en mayor o menor medida, por trabajo de reconstrucción.

---

## 14. Clases teóricas de imágenes

Para el análisis conceptual del proyecto, conviene distinguir al menos las siguientes clases.

### 14.1 Imágenes de baja complejidad descriptiva

Son imágenes cuya estructura puede expresarse mediante pocas reglas. Ejemplos típicos:

- iconos,
- botones,
- paneles,
- interfaces,
- formas geométricas,
- assets modulares,
- pixel art muy limpio,
- overlays simples.

En estos casos, se espera que:

\[
K_{SIC}(I) \ll S_R(I)
\]

### 14.2 Imágenes de complejidad descriptiva intermedia

Son imágenes con cierta estructura, pero también con detalle local moderado. Ejemplos:

- ilustración estilizada,
- sprites con sombras complejas,
- composiciones con mezcla de formas y textura.

Aquí SIC puede ganar, empatar o perder dependiendo de la riqueza de su lenguaje y de la calidad del compilador.

### 14.3 Imágenes de alta entropía o baja reducibilidad estructural

Son imágenes donde la variación local es intensa, poco regular o difícil de describir mediante reglas compactas. Ejemplos:

- fotografías,
- ruido,
- grano fino,
- texturas naturales caóticas,
- pintura digital con microdetalle impredecible.

En estos casos, cabe esperar que:

\[
K_{SIC}(I) \approx S_R(I)
\quad \text{o incluso} \quad
K_{SIC}(I) > S_R(I)
\]

---

## 15. Entropía y límite práctico de SIC

Aunque SIC no es un formato puramente estadístico, sigue estando sujeto a límites informacionales generales.

Si una imagen contiene una gran cantidad de variación irreductible, entonces ninguna representación estructural simple podrá comprimirla fuertemente sin pérdida sustancial o sin incorporar un formalismo excesivamente complejo.

Dicho de forma directa:

> Una imagen solo puede reducirse significativamente en SIC si posee regularidades explotables por el lenguaje del sistema.

Por eso SIC no debe diseñarse bajo la ilusión de superioridad universal.

---

## 16. Teorema operativo informal de SIC

Sin pretender aquí una demostración formal completa, la intuición central del sistema puede expresarse como el siguiente principio:

> Si una imagen puede describirse mediante un conjunto finito y compacto de reglas gráficas cuyo costo total es menor que el de su representación raster de referencia, entonces existe una ventaja potencial al representarla mediante SIC.

Este principio es la base de toda la ingeniería posterior del proyecto.

---

## 17. Plano cartesiano discreto y dominio operativo

Uno de los fundamentos operativos de SIC es tratar la imagen como un plano cartesiano discreto sobre el cual actúan instrucciones.

Sea el dominio:

\[
D = \{0,\dots,W-1\} \times \{0,\dots,H-1\}
\]

Toda instrucción SIC puede interpretarse, en última instancia, como una transformación parcial sobre regiones del dominio o sobre reglas de evaluación asociadas a ese dominio.

Esto permite pensar cada imagen como una composición de operaciones sobre coordenadas, y no solamente como almacenamiento de muestras independientes.

---

## 18. Descomposición por regiones

En muchos casos, una imagen puede representarse conceptualmente como una partición o cobertura del dominio mediante subconjuntos:

\[
D = R_1 \cup R_2 \cup \dots \cup R_m
\]

donde cada región \(R_i\) admite una descripción compacta mediante una familia de instrucciones o funciones locales.

Por ejemplo, una imagen puede modelarse como combinación de:

- regiones de color constante,
- regiones con gradiente,
- regiones generadas por símbolo,
- regiones sujetas a simetría,
- regiones con patrón repetido,
- regiones procedurales.

Esta idea justifica el enfoque de compilación estructural: convertir una imagen en un conjunto de regiones explicables.

---

## 19. Representación por función local

En lugar de pensar que cada región debe materializarse píxel por píxel, SIC permite modelar una región como una función local:

\[
f_i : R_i \rightarrow C
\]

La imagen total puede entonces entenderse como una combinación ordenada de funciones locales, sujetas a reglas de superposición, composición o prioridad.

En un sistema suficientemente general, la imagen final puede verse como una evaluación compuesta:

\[
I(x,y) = F\big(f_1, f_2, \dots, f_m, x, y\big)
\]

donde \(F\) representa las reglas del sistema para combinar las contribuciones visuales de cada componente.

---

## 20. Papel del conjunto de instrucciones

El poder descriptivo de SIC depende directamente de su ISA.

Si el conjunto de instrucciones es demasiado pobre, entonces muchas imágenes estructuradas requerirán descripciones largas e ineficientes.

Si el conjunto de instrucciones es demasiado rico o arbitrario, el sistema puede volverse:

- difícil de validar,
- costoso de ejecutar,
- ambiguo,
- peligroso desde el punto de vista de seguridad,
- difícil de optimizar.

Por tanto, el diseño teórico correcto de SIC exige una tensión controlada entre:

- expresividad,
- acotamiento,
- compacidad,
- ejecutabilidad.

---

## 21. Determinismo como requisito matemático

Sea \(P\) un programa SIC válido y sea \(\Omega\) un estado inicial válido. Entonces la semántica del sistema debe satisfacer:

\[
E(P,\Omega) = I
\]

de manera unívoca, bajo una versión fija del estándar.

Esto excluye ambigüedad interpretativa no controlada. Un mismo archivo SIC no debe producir resultados incompatibles entre implementaciones conformes.

El determinismo es una condición de corrección, no una preferencia de estilo.

---

## 22. Sistema híbrido como consecuencia teórica

La teoría misma del proyecto sugiere que SIC no debe aplicarse indiscriminadamente.

Sea \(\Phi(I)\) una función de decisión que estima si una imagen conviene representarla mediante SIC o mediante otro formato de referencia. Entonces puede definirse un sistema híbrido:

\[
\Phi(I) =
\begin{cases}
\text{SIC} & \text{si } S_{SIC}(I) < S_R(I) \\
\text{Raster alternativo} & \text{en otro caso}
\end{cases}
\]

Este principio no es accesorio. Es una consecuencia natural del hecho de que la eficiencia de SIC depende de la estructura de la imagen.

---

## 23. Aproximación computacional del problema

Determinar el mínimo exacto \(K_{SIC}(I)\) no es, en general, un problema trivial ni necesariamente abordable de forma óptima en todos los casos.

En la práctica, el compilador SIC deberá operar con:

- heurísticas,
- segmentación,
- detección de patrones,
- aproximaciones geométricas,
- simplificaciones,
- reglas de optimización.

Por ello, el problema real no es “hallar siempre la mejor descripción posible”, sino “hallar descripciones suficientemente buenas, compactas y rápidas de obtener”.

---

## 24. Implicaciones para el compilador

A partir del modelo teórico, el compilador PNG → SIC no debe entenderse como un simple conversor sintáctico, sino como un sistema de análisis estructural.

Su tarea consiste en aproximar, de manera práctica, una respuesta a la pregunta:

> ¿Qué secuencia de instrucciones explica de forma suficientemente compacta esta imagen?

Esto implica, al menos, las siguientes capacidades teóricas:

- identificar regiones,
- detectar uniformidad,
- reconocer patrones,
- identificar simetrías,
- elegir primitivas adecuadas,
- decidir si conviene o no emitir SIC.

---

## 25. Implicaciones para las métricas

Del modelo matemático se desprende que la evaluación de SIC no puede limitarse a una sola cifra.

La comparación entre SIC y otros formatos debe considerar, como mínimo:

- tamaño del archivo o representación,
- tiempo de compilación,
- tiempo de renderizado,
- exactitud o error visual,
- costo computacional total,
- adecuación al dominio de uso.

En consecuencia, el éxito del sistema depende de una medición multidimensional.

---

## 26. Límites teóricos reconocidos

El marco teórico de SIC reconoce desde el inicio los siguientes límites:

1. no toda imagen tiene una descripción corta dentro del lenguaje SIC;
2. la descripción mínima relativa a SIC puede ser difícil de aproximar de forma óptima;
3. el valor del sistema depende críticamente del diseño de su ISA;
4. una mejora de tamaño puede implicar mayor trabajo en tiempo de ejecución;
5. existe una tensión estructural entre expresividad, compacidad y seguridad.

Estos límites no debilitan la propuesta; la hacen intelectualmente honesta.

---

## 27. Hipótesis de investigación del proyecto

Como formulación inicial, SIC puede organizarse alrededor de las siguientes hipótesis.

### 27.1 Hipótesis principal

Existe una familia amplia y útil de imágenes 2D cuya complejidad descriptiva relativa a SIC es significativamente menor que la de su representación raster convencional.

### 27.2 Hipótesis operativa

Un lenguaje declarativo, finito y acotado puede capturar suficiente estructura visual como para resultar competitivo en dominios como UI, assets de videojuego, iconografía y contenido procedural simple.

### 27.3 Hipótesis de ingeniería

La combinación de un buen diseño de ISA, una máquina de ejecución determinista y un compilador estructural puede convertir a SIC en una representación práctica para casos especializados.

---

## 28. Consecuencias de diseño

Del modelo teórico se siguen varias decisiones de diseño de alto nivel.

### 28.1 SIC no debe aspirar a universalidad forzada

Su dominio natural debe asumirse desde el inicio.

### 28.2 El lenguaje debe ser limitado pero expresivo

Demasiada pobreza lo vuelve inútil; demasiada libertad lo vuelve inestable.

### 28.3 El proyecto debe admitir perfiles

No todo entorno necesita la misma expresividad ni el mismo costo de ejecución.

### 28.4 La selección de formato debe ser parte del sistema

No un parche posterior.

### 28.5 La medición empírica es obligatoria

Toda afirmación de ventaja debe contrastarse en benchmarks reales.

---

## 29. Resumen formal del modelo

De forma condensada, el modelo teórico de SIC puede resumirse en los siguientes puntos:

1. una imagen raster discreta es una función \(I : D \rightarrow C\);
2. un programa SIC es una sucesión finita de instrucciones \(P = (a_1,\dots,a_n)\);
3. una máquina de ejecución define una semántica \(E(P,\Omega)=I_P\);
4. la complejidad descriptiva relativa a SIC se idealiza como \(K_{SIC}(I)\);
5. SIC ofrece ventaja cuando el costo total de la descripción es menor que el de una representación raster de referencia;
6. esa ventaja depende de la estructura de la imagen;
7. por tanto, SIC es naturalmente un sistema selectivo y especializado.

---

## 30. Conclusión general

El modelo matemático y teórico de SIC parte de una idea simple pero profunda: una imagen puede entenderse como una función visual sobre un dominio discreto, y esa función no siempre necesita preservarse mediante su expansión completa en píxeles.

Cuando la imagen posee suficiente estructura, una descripción finita y ejecutable puede ser más adecuada que una enumeración exhaustiva de muestras. Esa es la base conceptual de SIC.

Sin embargo, el mismo análisis muestra que la eficacia de SIC no es universal. Depende de la reducibilidad descriptiva de cada imagen, del poder expresivo controlado de su lenguaje y del equilibrio entre tamaño, tiempo de ejecución y fidelidad. Por ello, SIC debe desarrollarse como un sistema formal, especializado y medible.

Este marco teórico no resuelve todavía la implementación, pero sí define el suelo firme sobre el que puede construirse: una semántica clara, una noción precisa de ventaja y una justificación rigurosa para usar instrucciones donde realmente representan mejor que los píxeles.

---

## 31. Relación con documentos posteriores

A partir de este documento, los siguientes desarrollos quedan inmediatamente justificados:

- **Especificación del formato `.sic`**, para formalizar la serialización;
- **ISA de SIC**, para definir el lenguaje concreto;
- **Máquina de renderizado**, para fijar la semántica operativa;
- **Compilador PNG → SIC**, para aproximar la complejidad descriptiva en la práctica;
- **Métricas y benchmarking**, para validar empíricamente la hipótesis de ventaja;
- **Modelo de seguridad**, para preservar acotamiento y determinismo.

Este documento, por tanto, debe tratarse como la base formal del proyecto y como referencia para toda decisión técnica posterior.

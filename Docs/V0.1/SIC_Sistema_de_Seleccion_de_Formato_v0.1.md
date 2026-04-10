# SIC — Sistema de Selección de Formato v0.1

**Estado:** Borrador técnico inicial  
**Nombre oficial del proyecto:** SIC — *Sucesión Image Codec*  
**Documento:** Sistema de Selección de Formato  
**Versión del documento:** 0.1  
**Idioma base:** Español  

---

## 1. Propósito del documento

Este documento define el **Sistema de Selección de Formato** de **SIC v0.1**. Su objetivo es formalizar el componente encargado de decidir, para una imagen de entrada, si conviene representarla mediante:

- **SIC**
- **PNG**
- **WebP**

La razón de existir de este sistema es estructural: SIC no fue concebido como un reemplazo universal de todos los formatos raster, sino como un formato especializado que debe usarse **donde aporta ventaja real**. En consecuencia, el ecosistema SIC necesita un mecanismo explícito que determine cuándo la imagen debe:

1. compilarse a SIC,
2. conservarse como PNG,
3. migrarse a WebP,
4. o rechazarse para SIC en el perfil actual.

Este documento define ese mecanismo.

---

## 2. Relación con el resto del proyecto

El Sistema de Selección de Formato existe porque ya quedó definido, en documentos previos del proyecto, que SIC es un sistema **selectivo e híbrido**, no universal. El **Modelo Matemático y Teórico** ya plantea una función conceptual de decisión entre SIC y una representación raster de referencia, y la **Especificación General** ya reconoce que SIC debe convivir con otros formatos. El **Compilador PNG → SIC v0.1** también asume que puede haber rechazo explícito cuando SIC no conviene. Este documento toma esa intuición y la convierte en subsistema formal. fileciteturn2file5 fileciteturn2file2 fileciteturn2file8

---

## 3. Tesis central del selector

La tesis central de este componente puede expresarse así:

> No toda imagen debe compilarse a SIC; la decisión correcta depende de señales estructurales de la imagen, del perfil activo y de una estimación del costo/beneficio entre SIC y los formatos raster de referencia.

De aquí se sigue que el selector no es un accesorio del proyecto. Es una pieza central de su honestidad técnica.

---

## 4. Objetivos del sistema de selección

El sistema de selección debe cumplir, como mínimo, los siguientes objetivos:

1. determinar si una imagen es candidata razonable para SIC,
2. distinguir entre imágenes estructuradas y de alta entropía,
3. recomendar el formato más conveniente entre SIC, PNG y WebP,
4. reducir trabajo innecesario del compilador SIC sobre entradas evidentemente inadecuadas,
5. servir como primera capa de inteligencia del pipeline híbrido,
6. y permitir evolución futura hacia modelos más sofisticados sin romper el diseño actual.

---

## 5. Naturaleza del sistema

### 5.1 Sistema de decisión, no solo clasificación

El selector no debe limitarse a etiquetar imágenes. Debe producir una **decisión operativa**:

- usar SIC,
- usar PNG,
- usar WebP,
- o mantener el archivo fuente sin cambio si así lo define el entorno.

### 5.2 Sistema guiado por features

La decisión debe basarse en **features estructurales de la imagen**, no en intuiciones informales.

### 5.3 Sistema dependiente del perfil

La elección no depende únicamente de la imagen. También depende de:

- el perfil SIC activo,
- las capacidades implementadas del compilador,
- y las restricciones del entorno (por ejemplo, prioridad en tamaño, velocidad o fidelidad).

---

## 6. Entradas del sistema de selección

El selector debe recibir, como mínimo:

### 6.1 Imagen normalizada

Una representación raster ya decodificada, equivalente a un buffer `RGBA8`, junto con:

- ancho,
- alto,
- y acceso a píxel.

### 6.2 Perfil de decisión

Debe existir una configuración equivalente a `FormatSelectionProfile`, que indique:

- prioridad principal del sistema,
- perfil SIC activo,
- formatos raster disponibles,
- si la aproximación está permitida,
- y límites relevantes del entorno.

### 6.3 Metadatos opcionales del entorno

Opcionalmente, el selector puede considerar información como:

- tipo de asset esperado,
- canal de destino (UI, sprite, textura, preview, almacenamiento),
- restricciones de tiempo de compilación,
- o hints explícitos del usuario.

---

## 7. Salidas del sistema de selección

La salida del selector debe estar claramente tipada.

### 7.1 Decisión principal

Se recomienda un enum o contrato equivalente a:

- `UseSic`
- `UsePng`
- `UseWebP`
- `Undecided`
- `RejectForSic`

### 7.2 Score o confianza

La decisión puede ir acompañada por una puntuación o nivel de confianza.

### 7.3 Reporte explicativo

Se recomienda devolver también:

- features medidas,
- score por candidato,
- razón principal de la decisión,
- y si hubo descarte temprano.

Esto es importante para debugging, benchmarking y trazabilidad.

---

## 8. Formatos objetivo y criterio general

### 8.1 SIC

Debe recomendarse cuando la imagen exhiba suficiente estructura como para que una representación por instrucciones tenga probabilidad real de ser ventajosa.

### 8.2 PNG

Debe recomendarse especialmente cuando:

- se necesita fidelidad exacta,
- la imagen tiene pocos colores y ya comprime bien en PNG,
- existe transparencia importante,
- o la imagen no es ideal para SIC pero tampoco se beneficia claramente de WebP.

### 8.3 WebP

Debe recomendarse especialmente cuando:

- la imagen es raster y no estructural,
- se busca mejor compresión raster que PNG,
- y el entorno admite ese formato.

### 8.4 Principio general

El selector no debe enamorarse de SIC. Debe elegir el formato que mejor se ajuste al contenido y al contexto.

---

## 9. Features principales de la imagen

El sistema de selección v0.1 debe basarse, como mínimo, en las siguientes familias de features.

### 9.1 Entropía o variación local

Busca estimar cuánto “orden” o “caos” contiene la imagen.

### 9.2 Repetición

Busca estimar cuánto contenido visual se repite o podría reutilizarse.

### 9.3 Bordes y geometría

Busca estimar si la imagen contiene límites claros, shapes y estructura visual compacta.

Estas tres familias son las mínimas obligatorias pedidas para el sistema. A partir de ellas se construye la lógica del selector.

---

## 10. Feature: entropía

### 10.1 Intuición

Una imagen de baja entropía visual suele contener:

- regiones uniformes,
- pocos colores dominantes,
- cambios suaves,
- poca variación local impredecible.

Una imagen de alta entropía suele contener:

- ruido,
- fotografía,
- textura orgánica,
- detalle local irregular,
- muchos cambios pequeños difíciles de describir estructuralmente.

### 10.2 Objetivo dentro del selector

La entropía sirve como señal principal para saber si vale la pena siquiera intentar SIC.

### 10.3 Indicadores prácticos recomendados

El selector v0.1 puede estimar entropía mediante señales como:

- cantidad de colores únicos,
- concentración de colores dominantes,
- variación promedio entre píxeles vecinos,
- densidad de cambios locales,
- proporción de regiones uniformes.

### 10.4 Interpretación operativa

- **Entropía baja** favorece SIC o PNG.
- **Entropía intermedia** requiere análisis adicional.
- **Entropía alta** favorece rechazo para SIC y posible preferencia por WebP.

---

## 11. Feature: repetición

### 11.1 Intuición

La repetición es una de las señales más valiosas para SIC porque puede transformarse en:

- símbolos reutilizables,
- composición modular,
- reducción estructural del programa.

### 11.2 Qué se quiere detectar

El selector debe buscar indicios de:

- subfiguras repetidas,
- patrones visuales idénticos o casi idénticos,
- bloques duplicados,
- simetrías parciales,
- repeticiones bajo traslación,
- repeticiones bajo escala simple cuando sea razonable.

### 11.3 Indicadores prácticos recomendados

En v0.1, sin exigir análisis excesivamente costoso, pueden usarse señales como:

- coincidencia de subregiones,
- repetición de bounding boxes con contenido similar,
- repetición de componentes conectados,
- mosaicos locales repetidos,
- frecuencia de shapes similares.

### 11.4 Interpretación operativa

- **Repetición alta** favorece SIC.
- **Repetición media** puede favorecer SIC si otras señales acompañan.
- **Repetición baja** no invalida SIC, pero reduce una de sus ventajas más claras.

---

## 12. Feature: bordes

### 12.1 Intuición

Los bordes permiten estimar si la imagen tiene estructura geométrica clara o si predomina una variación difusa y orgánica.

### 12.2 Qué se quiere detectar

El selector debe observar:

- presencia de contornos definidos,
- continuidad de bordes,
- predominio de líneas claras,
- formas cerradas,
- y organización geométrica general.

### 12.3 Indicadores prácticos recomendados

En v0.1 pueden usarse señales como:

- densidad de bordes,
- continuidad de contornos,
- orientación dominante de bordes,
- proporción de bordes rectilíneos,
- distribución espacial de las transiciones de color.

### 12.4 Interpretación operativa

- **Bordes claros y compactos** favorecen SIC.
- **Bordes caóticos o difusos** reducen su conveniencia.
- **Ausencia casi total de borde** puede ser compatible con SIC si predominan gradientes o regiones uniformes.

---

## 13. Features complementarias recomendadas

Aunque el mínimo pedido del sistema es entropía, repetición y bordes, se recomienda considerar además estas señales.

### 13.1 Transparencia

La estructura del canal alfa puede influir fuertemente en la selección.

### 13.2 Uniformidad regional

Puede indicar facilidad para usar `CLEAR`, `FILL_RECT` o shapes similares.

### 13.3 Dominancia cromática

Una paleta pequeña o colores repetidos pueden favorecer SIC o PNG.

### 13.4 Complejidad geométrica estimada

Ayuda a distinguir entre shapes estructurados y detalle orgánico.

### 13.5 Dimensión de la imagen

El mismo patrón estructural puede comportarse distinto en tamaños extremos.

---

## 14. Modelo heurístico v0.1

La primera versión del selector debe ser **heurística**, no basada en aprendizaje automático.

### 14.1 Justificación

Un modelo heurístico permite:

- claridad,
- explicabilidad,
- bajo costo de implementación,
- control fino,
- y alineación directa con la filosofía actual del proyecto.

### 14.2 Naturaleza del modelo

Se recomienda un modelo de puntuación basado en reglas o weighted scoring.

### 14.3 Forma general

El selector puede calcular, por ejemplo:

```text
SicScore  = f(entropía, repetición, bordes, uniformidad, alpha, clase esperada)
PngScore  = g(paleta pequeña, exactitud, transparencia, estabilidad de color)
WebPScore = h(entropía alta, raster complejo, compresión raster esperada)
```

y luego elegir el formato con mejor puntaje bajo las restricciones del perfil.

---

## 15. Reglas heurísticas iniciales recomendadas

### 15.1 Regla 1 — Alta entropía penaliza SIC

Si la imagen supera un umbral alto de variación local y no muestra repetición significativa, debe desaconsejarse SIC.

### 15.2 Regla 2 — Repetición favorece SIC

Si existen estructuras claramente repetidas, el score de SIC debe aumentar de forma significativa.

### 15.3 Regla 3 — Bordes claros favorecen SIC

Si la imagen tiene bordes definidos, regiones compactas y geometría clara, SIC debe ganar puntuación.

### 15.4 Regla 4 — Pocos colores favorecen PNG o SIC según estructura

Una imagen con pocos colores no siempre implica SIC. Si además tiene geometría clara, puede favorecer SIC; si solo es raster muy simple, PNG puede seguir siendo excelente.

### 15.5 Regla 5 — Transparencia compleja exige cautela

Alpha complejo puede complicar SIC en perfiles tempranos, aunque no necesariamente lo invalida.

### 15.6 Regla 6 — Duda razonable no fuerza SIC

Si el selector no encuentra señales suficientemente fuertes a favor de SIC, debe preferir una salida raster segura.

---

## 16. Modelo de decisión formal mínimo

El selector puede conceptualizarse como una función:

\[
\Phi(I, \Pi) ightarrow F
\]

donde:

- \(I\) es la imagen de entrada,
- \(\Pi\) es el perfil del sistema,
- \(F\) es el formato recomendado.

### 16.1 Dominio de salida sugerido

\[
F \in \{ SIC, PNG, WebP \}
\]

### 16.2 Regla general

La decisión debe ser el resultado de:

- features de imagen,
- capacidad real del perfil SIC activo,
- y objetivo del entorno.

---

## 17. Sistema de scoring recomendado

### 17.1 Estructura sugerida

Se recomienda una estructura como:

- `EntropyScore`
- `RepetitionScore`
- `EdgeStructureScore`
- `TransparencyComplexityScore`
- `PaletteCompactnessScore`
- `SicSuitabilityScore`
- `PngSuitabilityScore`
- `WebPSuitabilityScore`

### 17.2 Ventaja

Esto permite no solo decidir, sino entender **por qué** se tomó la decisión.

### 17.3 Política de transparencia

El sistema debe poder explicar su veredicto. Un selector opaco vuelve muy difícil depurar el pipeline.

---

## 18. Integración en el pipeline general

El Sistema de Selección de Formato debe integrarse como fase explícita del pipeline híbrido del proyecto.

### 18.1 Flujo conceptual recomendado

```text
Entrada visual
  -> Normalización raster
  -> Extracción de features
  -> Selección de formato
      -> SIC   -> Compilador PNG → SIC -> Validación -> Render / almacenamiento
      -> PNG   -> Conservación / exportación PNG
      -> WebP  -> Codificación o exportación WebP
```

### 18.2 Lugar exacto del selector

El selector debe ubicarse **antes** de la compilación estructural costosa, pero **después** de una normalización básica que permita medir features de forma confiable.

### 18.3 Beneficio

Esto ahorra trabajo al compilador SIC y refuerza el carácter híbrido del ecosistema.

---

## 19. Integración con el compilador SIC

### 19.1 Relación principal

El selector no reemplaza al compilador; lo antecede y lo filtra.

### 19.2 Política operativa recomendada

- Si el selector elige SIC, se invoca el compilador.
- Si el compilador luego falla o rechaza, el pipeline puede:
  - registrar el rechazo,
  - degradar a PNG/WebP,
  - o devolver fallo explícito según el entorno.

### 19.3 Relación con rechazo inteligente

El selector debe verse como la primera barrera de decisión; el compilador aún conserva el derecho de rechazar si la síntesis real no resulta conveniente.

---

## 20. Integración con benchmarking

El selector también debe medirse.

### 20.1 Métricas relevantes del selector

Se recomienda medir al menos:

- tasa de selección SIC por clase,
- tasa de rechazo por clase,
- precisión de selección esperada,
- tiempo de decisión,
- y correlación entre predicción y resultado final del compilador.

### 20.2 Razón

No basta con que el selector exista. Debe demostrar que realmente mejora el pipeline.

---

## 21. Modos del selector

### 21.1 Modo conservador

Favorece PNG/WebP salvo cuando las señales a favor de SIC son claras.

### 21.2 Modo exploratorio

Permite intentar SIC en casos más dudosos para investigación.

### 21.3 Modo estricto de producción

Solo autoriza SIC si la probabilidad de ventaja y conformidad con el perfil es alta.

---

## 22. Sistema futuro basado en ML

### 22.1 Posibilidad futura

En versiones posteriores, el selector podría evolucionar hacia un modelo asistido por machine learning.

### 22.2 Qué aprendería ese modelo

Un modelo futuro podría predecir, a partir de features o incluso directamente desde la imagen, cosas como:

- probabilidad de que SIC reduzca tamaño,
- probabilidad de compilación válida,
- probabilidad de exactitud suficiente,
- recomendación óptima entre SIC, PNG y WebP.

### 22.3 Restricción importante

En v0.1, el ML **no es necesario** ni recomendable como pieza base. El sistema debe comenzar siendo explicable, controlable y heurístico.

### 22.4 Uso futuro razonable

El ML podría añadirse como:

- capa de recomendación,
- sistema de priorización,
- o clasificador auxiliar encima del selector heurístico.

Nunca debería introducir opacidad absoluta en decisiones críticas del pipeline sin herramientas de explicación.

---

## 23. Criterios de éxito del selector v0.1

El Sistema de Selección de Formato v0.1 puede considerarse exitoso si logra:

1. identificar correctamente una fracción importante de imágenes estructuradas aptas para SIC,
2. evitar que SIC se aplique masivamente a imágenes de alta entropía,
3. reducir trabajo innecesario del compilador,
4. mejorar la calidad del pipeline híbrido,
5. y hacerlo con reglas simples, explícitas y medibles.

---

## 24. Casos mínimos de prueba

### 24.1 Caso A — Botón UI simple

Esperado: **SIC**

### 24.2 Caso B — Badge geométrico con alpha limpio

Esperado: **SIC** o **PNG** según perfil, pero nunca WebP por simple costumbre.

### 24.3 Caso C — Pixel art pequeño con paleta limitada

Esperado: **PNG** o **SIC**, según estructura y repetición.

### 24.4 Caso D — Fondo con gradiente lineal simple

Esperado: **SIC**

### 24.5 Caso E — Fotografía

Esperado: **WebP** o rechazo para SIC.

### 24.6 Caso F — Textura orgánica ruidosa

Esperado: **WebP** o PNG según contexto, pero no SIC.

### 24.7 Caso G — Múltiples íconos repetidos

Esperado: **SIC**

---

## 25. Riesgos del selector

### 25.1 Falsos positivos

Elegir SIC cuando no conviene.

### 25.2 Falsos negativos

Perder una oportunidad buena para SIC.

### 25.3 Sobreajuste heurístico

Diseñar reglas demasiado pegadas a unos pocos casos.

### 25.4 Selección lenta

Hacer del selector una capa casi tan costosa como el compilador.

### 25.5 Falta de trazabilidad

No poder explicar por qué se eligió un formato.

El documento asume que estos riesgos deben medirse y controlarse.

---

## 26. Arquitectura física recomendada

Dentro de la solución global del proyecto, este sistema debería vivir en un módulo equivalente a:

- `Sic.Selection`
o
- como subsistema claramente delimitado dentro de `Sic.Compiler`, según la estrategia de implementación elegida.

### 26.1 Subcomponentes recomendados

- `FeatureExtraction`
- `Scoring`
- `DecisionPolicy`
- `SelectionReport`
- `SelectionProfiles`

### 26.2 Dependencias razonables

Puede depender de:

- `Sic.Contracts`
- utilidades del compilador
- módulos de análisis raster

pero no debe depender del renderer completo para tomar decisiones básicas.

---

## 27. Conclusión general

El Sistema de Selección de Formato v0.1 es la pieza que convierte a SIC en un ecosistema híbrido realmente inteligente. Sin esta capa, SIC corre el riesgo de ser aplicado donde no corresponde, perdiendo la honestidad técnica que le da sentido al proyecto.

Este sistema formaliza cómo decidir entre SIC, PNG y WebP a partir de señales concretas de la imagen, especialmente entropía, repetición y bordes. En v0.1 debe comenzar como modelo heurístico, explícito y explicable, e integrarse antes del compilador estructural costoso.

Eso permite que SIC no solo exista como formato, sino como **decisión correcta dentro de un pipeline real**.

---

## 28. Resumen ejecutivo

El Sistema de Selección de Formato de SIC v0.1 decide entre SIC, PNG y WebP usando features de la imagen como entropía, repetición y bordes, apoyado por un modelo heurístico explicable. Su función es detectar cuándo una imagen tiene suficiente estructura como para justificar SIC y cuándo conviene conservar un formato raster más natural.

Debe integrarse antes del compilador SIC dentro del pipeline híbrido del sistema, producir una decisión tipada y reportable, y dejar abierta una evolución futura hacia modelos más sofisticados, incluido ML, sin depender de ellos en la fase inicial.

# SIC — Perfil Mínimo Implementable v0.1

**Estado:** Borrador técnico de implementación inicial  
**Nombre oficial del proyecto:** SIC — *Sucesión Image Codec*  
**Documento:** Perfil Mínimo Implementable  
**Versión del documento:** 0.1  
**Idioma base:** Español  

---

## 1. Propósito del documento

Este documento define el **Perfil Mínimo Implementable** de **SIC v0.1**, es decir, el subconjunto explícito del sistema que debe construirse primero para obtener una implementación funcional, coherente y demostrable sin cargar de complejidad innecesaria la fase inicial del proyecto.

Su función es traducir la arquitectura teórica ya definida en una forma pragmática y ejecutable. Mientras la **Especificación General**, el **Modelo Matemático y Teórico**, la **ISA**, el **Formato `.sic`** y la **Máquina de Renderizado** describen el sistema en sentido amplio, este documento responde una pregunta distinta:

> ¿Cuál es el menor subconjunto de SIC que vale la pena implementar para validar el paradigma de forma real?

Este perfil debe servir como referencia inmediata para el desarrollo del primer prototipo.

---

## 2. Naturaleza del perfil mínimo

El Perfil Mínimo Implementable no es una redefinición de SIC ni una versión alternativa del estándar. Es un **subconjunto deliberadamente reducido** del sistema completo, elegido con tres objetivos principales:

1. **demostrar viabilidad**,  
2. **mantener consistencia con el diseño global**,  
3. **minimizar el costo de implementación inicial**.

Su propósito no es maximizar compresión desde el primer día, sino construir una base operativa que permita:

- crear archivos `.sic` pequeños,
- cargarlos,
- ejecutarlos,
- rasterizarlos correctamente,
- y probar que el modelo de representación por instrucciones realmente funciona.

---

## 3. Criterios de selección del perfil

Para decidir qué entra y qué no entra en este perfil, se adoptan los siguientes criterios:

### 3.1 Alto valor demostrativo

Se priorizan las funciones que mejor exhiben la ventaja conceptual de SIC sobre recursos visuales estructurados.

### 3.2 Baja complejidad relativa

Se excluyen inicialmente las funciones cuyo costo técnico sea alto y cuyo valor temprano no justifique su incorporación.

### 3.3 Compatibilidad con la arquitectura futura

Nada de lo que entre en este perfil debe contradecir las decisiones fundamentales ya fijadas para el sistema general.

### 3.4 Enfoque sobre imágenes estructuradas

El perfil debe favorecer casos donde SIC tiene sentido natural: UI, iconos, paneles, shapes, bloques visuales y composición modular básica.

### 3.5 Implementabilidad realista

Una sola persona o un equipo pequeño deben poder implementar este perfil sin requerir una infraestructura excesiva.

---

## 4. Objetivo del prototipo mínimo

El objetivo práctico de este perfil es permitir que el sistema haga lo siguiente:

> cargar un archivo `.sic` válido, interpretar un subconjunto central de instrucciones, renderizar correctamente una imagen 2D estructurada y producir una salida raster equivalente.

Si ese objetivo se cumple con estabilidad, puede afirmarse que **SIC ya existe como sistema ejecutable**, aunque aún no esté completo.

---

## 5. Casos de uso objetivo del perfil mínimo

El perfil v0.1 está diseñado para cubrir de manera prioritaria casos como:

- botones,
- tarjetas o paneles,
- iconos geométricos simples,
- banners simples,
- overlays,
- badges,
- fondos compuestos por bloques y gradientes,
- elementos UI reutilizables,
- assets 2D de baja complejidad descriptiva.

No pretende cubrir aún:

- fotografía,
- ilustración compleja,
- texturas procedurales ricas,
- patrones complejos,
- curvas avanzadas,
- composiciones artísticas densas.

---

## 6. Decisión central del perfil

El Perfil Mínimo Implementable v0.1 declara lo siguiente:

> En la primera implementación real de SIC, el sistema debe centrarse en composición estructural de formas, color y transformaciones básicas, con soporte opcional de símbolos reutilizables, dejando fuera cualquier característica que no sea esencial para demostrar el paradigma.

Esta decisión implica que el primer prototipo no debe intentar ser ambicioso donde aún no lo necesita.

---

## 7. Componentes del sistema incluidos en el perfil

El perfil mínimo v0.1 incluye los siguientes componentes:

1. **lector básico del formato `.sic`**
2. **validador estructural básico**
3. **cargador de recursos mínimos**
4. **máquina de renderizado mínima**
5. **serializador o generador básico de archivos**
6. **conjunto reducido de archivos de prueba**
7. **salida raster final** (por ejemplo, PNG de validación o framebuffer interno exportable)

---

## 8. Componentes excluidos del perfil

Quedan explícitamente fuera del perfil mínimo inicial:

- compilador general PNG → SIC,
- optimización automática avanzada,
- soporte normativo de patrones repetitivos complejos,
- soporte obligatorio de `FILL_NOISE`,
- herramientas de edición visual,
- antialiasing sofisticado como requisito,
- compresión adicional de payloads,
- cuantización geométrica agresiva,
- perfiles multiplataforma avanzados,
- soporte GPU normativo,
- modelo de benchmarking completo,
- y cualquier semántica abierta de scripting.

Estas capacidades no quedan descartadas para el proyecto; simplemente no son necesarias en el primer umbral de existencia operativa.

---

## 9. Subconjunto del formato `.sic` admitido

El Perfil Mínimo Implementable v0.1 soporta únicamente el siguiente subconjunto del formato general.

### 9.1 Header

Se admite el header completo definido por la especificación del formato `.sic` v0.1.

### 9.2 Chunks soportados

El perfil mínimo admite:

- `META` — opcional
- `PLTE` — opcional
- `SYMB` — opcional
- `CODE` — obligatorio

### 9.3 Chunks excluidos en esta fase

El perfil mínimo **no requiere** soporte para:

- `PATT`

Un archivo que use `PATT` queda fuera del perfil mínimo, aunque no necesariamente fuera del estándar general.

### 9.4 Consecuencia práctica

Un renderizador de perfil mínimo puede declararse conforme al perfil v0.1 aunque rechace archivos con patrones, siempre que implemente correctamente el subconjunto definido aquí.

---

## 10. Modelo de color del perfil mínimo

### 10.1 Soporte obligatorio

El perfil debe soportar:

- color directo `RGBA8`
- canal alfa
- mezcla `source-over`

### 10.2 Soporte opcional pero recomendado

Se recomienda soportar además:

- paleta indexada `PLTE`

### 10.3 Alcance de la paleta

Si el perfil decide soportar paleta, debe hacerlo conforme a la especificación general del formato. Si una primera implementación no soporta `PLTE`, debe declararse explícitamente como una limitación temporal del prototipo, no como una redefinición del perfil.

---

## 11. Subconjunto de la ISA admitido

El Perfil Mínimo Implementable v0.1 incluye obligatoriamente las siguientes instrucciones:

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

### 11.1 Instrucciones opcionales dentro del perfil temprano

Pueden implementarse de forma temprana, pero no son obligatorias para declarar cumplimiento mínimo:

- `FILL_ELLIPSE`
- `STROKE_RECT`
- `STROKE_CIRCLE`
- `ROTATE`

### 11.2 Instrucciones excluidas del perfil mínimo

Quedan fuera del perfil mínimo:

- `DRAW_PATTERN`
- `FILL_RADIAL_GRADIENT`
- `FILL_NOISE`

Y, por consistencia con la serialización general:

- `DEFINE_SYMBOL` y `DEFINE_PATTERN` no se implementan como instrucciones de stream, sino como estructuras de contenedor (`SYMB`, `PATT`) según el formato general.

---

## 12. Justificación del subconjunto elegido

El subconjunto anterior es suficiente para demostrar varios puntos críticos del proyecto:

### 12.1 `CLEAR`

Demuestra inicialización explícita del canvas.

### 12.2 `FILL_RECT`, `FILL_ROUND_RECT`, `FILL_CIRCLE`, `FILL_POLYGON`

Cubren la base geométrica necesaria para una gran cantidad de recursos estructurados.

### 12.3 `FILL_LINEAR_GRADIENT`

Demuestra que SIC no solo representa shapes planas, sino también campos visuales compactos.

### 12.4 `DRAW_SYMBOL`

Demuestra reutilización estructural, uno de los beneficios más importantes del sistema.

### 12.5 `PUSH_STATE`, `POP_STATE`, `TRANSLATE`, `SCALE`, `SET_CLIP_RECT`

Demuestran composición, reutilización contextual y control espacial sin necesidad de duplicar geometría.

En conjunto, estas instrucciones permiten construir interfaces, iconos y bloques visuales suficientemente ricos para validar el paradigma.

---

## 13. Recursos auxiliares incluidos

### 13.1 Símbolos

El perfil mínimo admite símbolos (`SYMB`) como mecanismo principal de reutilización estructural.

### 13.2 Patrones

Los patrones (`PATT`) quedan fuera del perfil mínimo porque su valor temprano no compensa el costo adicional de expansión, repetición y validación.

### 13.3 Metadatos

`META` puede ser leído o ignorado sin afectar la conformidad del renderer respecto al núcleo visual.

---

## 14. Máquina de renderizado mínima requerida

Una implementación conforme al perfil debe construir, como mínimo, una máquina capaz de:

1. leer el header,
2. cargar chunks admitidos,
3. validar streams básicos,
4. crear un canvas RGBA8,
5. mantener estado gráfico mínimo,
6. ejecutar el `CODE` principal,
7. resolver símbolos,
8. rasterizar primitivas soportadas,
9. aplicar clipping y transformación,
10. devolver una imagen final rasterizada.

---

## 15. Estado gráfico mínimo obligatorio

El perfil mínimo exige mantener correctamente:

- transformación activa,
- clip activo,
- pila de estados.

No se requiere soporte para estados gráficos adicionales fuera de estos elementos.

---

## 16. Reglas de composición obligatorias

Toda implementación del perfil debe respetar:

- orden secuencial de instrucciones,
- mezcla `source-over`,
- clip rectangular activo,
- transformación acumulativa,
- y terminación por `END`.

Estas reglas no son opcionales, porque sostienen la semántica visual del perfil.

---

## 17. Validación mínima obligatoria

Una implementación conforme al perfil debe rechazar, como mínimo, archivos con cualquiera de los siguientes problemas:

1. header inválido,
2. ausencia de chunk `CODE`,
3. tamaños incoherentes,
4. opcode no soportado por el perfil,
5. `PayloadLength` inconsistente,
6. símbolo inexistente en `DRAW_SYMBOL`,
7. `POP_STATE` con pila vacía,
8. geometría inválida donde la ISA no lo permite,
9. `END` ausente,
10. bytes sobrantes después de `END` en `CODE`,
11. valores numéricos no finitos,
12. referencias circulares prohibidas entre símbolos.

---

## 18. Política de no ambición temprana

El perfil mínimo adopta un principio importante:

> Si una capacidad no es necesaria para demostrar que SIC representa y reconstruye imágenes estructuradas de forma válida, entonces no debe entrar en la primera implementación.

Este principio protege al proyecto de tres peligros clásicos:

- sobreingeniería,
- especificación prematuramente barroca,
- y retraso crónico por intentar cubrir todo desde el inicio.

---

## 19. Forma mínima de archivo válida dentro del perfil

Un archivo conforme al perfil puede ser tan simple como:

```text
Header
CODE
```

donde el `CODE` contenga algo como:

```text
CLEAR
FILL_RECT
END
```

Y también puede incluir:

```text
Header
SYMB
CODE
```

para demostrar reutilización estructural con `DRAW_SYMBOL`.

Este detalle es importante: el perfil mínimo debe admitir tanto archivos extremadamente simples como ejemplos con composición modular básica.

---

## 20. Conjunto mínimo de pruebas de conformidad

Para afirmar que una implementación cumple el Perfil Mínimo Implementable v0.1, debe pasar al menos las siguientes pruebas conceptuales.

### 20.1 Prueba A — Fondo uniforme

Archivo con `CLEAR` y `END`.

**Objetivo:** comprobar inicialización, color y terminación.

### 20.2 Prueba B — Shape rectangular

Archivo con `CLEAR`, `FILL_RECT`, `END`.

**Objetivo:** comprobar geometría base.

### 20.3 Prueba C — Shape con radio

Archivo con `FILL_ROUND_RECT`.

**Objetivo:** comprobar geometría compuesta simple.

### 20.4 Prueba D — Círculo

Archivo con `FILL_CIRCLE`.

**Objetivo:** comprobar primitivas radiales básicas.

### 20.5 Prueba E — Polígono

Archivo con `FILL_POLYGON`.

**Objetivo:** comprobar shapes arbitrarias.

### 20.6 Prueba F — Gradiente lineal

Archivo con `FILL_LINEAR_GRADIENT`.

**Objetivo:** comprobar interpolación determinista.

### 20.7 Prueba G — Transformación con estado

Archivo con `PUSH_STATE`, `TRANSLATE`, `SCALE`, `POP_STATE`.

**Objetivo:** comprobar estado gráfico acumulado y restauración.

### 20.8 Prueba H — Clip rectangular

Archivo con `SET_CLIP_RECT`.

**Objetivo:** comprobar recorte efectivo.

### 20.9 Prueba I — Símbolo reutilizable

Archivo con un chunk `SYMB` y `DRAW_SYMBOL`.

**Objetivo:** comprobar reutilización estructural.

### 20.10 Prueba J — Error esperado

Archivo con `POP_STATE` sin `PUSH_STATE`.

**Objetivo:** comprobar invalidación correcta.

---

## 21. Criterios para considerar exitoso el primer prototipo

El primer prototipo de SIC puede considerarse exitoso si logra lo siguiente:

1. abrir un archivo `.sic` del perfil,
2. validarlo correctamente,
3. renderizarlo sin ambigüedad,
4. producir una salida raster verificable,
5. soportar símbolos básicos,
6. fallar correctamente ante entradas inválidas,
7. y hacerlo con una arquitectura suficientemente clara para crecer después.

No es necesario que el primer prototipo tenga:

- compresión extrema,
- compilación automática desde PNG,
- velocidad máxima,
- optimización avanzada,
- ni soporte completo del estándar general.

---

## 22. Relación entre este perfil y la versión global del proyecto

Este perfil no reemplaza al sistema general, sino que funciona como su **núcleo inicial implementable**.

La relación correcta es la siguiente:

- la **Especificación General** define la identidad del proyecto,
- el **Modelo Teórico** explica por qué SIC tiene sentido,
- la **ISA** define el lenguaje completo de v0.1,
- el **Formato** define la serialización,
- la **Máquina de Renderizado** define la semántica operativa,
- y este **Perfil Mínimo Implementable** define qué parte de todo eso se construye primero.

---

## 23. Lo que este perfil demuestra

Si se implementa correctamente, este perfil demuestra que SIC ya es capaz de:

- describir imágenes mediante instrucciones,
- reconstruirlas en runtime,
- reutilizar componentes,
- reducir el problema visual a una representación estructural,
- y operar como un sistema técnico real, no solo como una idea teórica.

Ese umbral es extremadamente importante. A partir de ahí, todo crecimiento futuro deja de partir del vacío.

---

## 24. Lo que este perfil todavía no intenta demostrar

El perfil mínimo aún no demuestra:

- superioridad empírica general de compresión,
- rendimiento óptimo,
- aplicabilidad a todos los tipos de imagen,
- ni la capacidad plena del futuro compilador.

Eso está bien. El objetivo aquí no es “ganar todo”, sino **existir bien**.

---

## 25. Criterio de cierre del perfil v0.1

Se considerará que el Perfil Mínimo Implementable v0.1 está cerrado cuando exista, al menos:

1. una especificación estable del perfil,
2. un lector funcional,
3. un renderer funcional,
4. un conjunto pequeño de archivos `.sic` válidos,
5. una batería mínima de pruebas,
6. y un mecanismo de exportación o visualización del resultado.

Una vez alcanzado ese punto, el proyecto puede pasar a la siguiente etapa: ampliación del soporte, compilación inicial y benchmarking.

---

## 26. Recomendación de implementación por fases

Aunque este documento define un perfil único, se recomienda construirlo por fases internas.

### Fase 1
- `CLEAR`
- `FILL_RECT`
- `END`

### Fase 2
- `FILL_ROUND_RECT`
- `FILL_CIRCLE`
- `FILL_POLYGON`

### Fase 3
- `FILL_LINEAR_GRADIENT`

### Fase 4
- `PUSH_STATE`
- `POP_STATE`
- `TRANSLATE`
- `SCALE`
- `SET_CLIP_RECT`

### Fase 5
- `SYMB`
- `DRAW_SYMBOL`

Esta progresión reduce fricción y permite validar el sistema paso a paso.

---

## 27. Conclusión general

El Perfil Mínimo Implementable v0.1 define el primer punto en el que SIC deja de ser solo un proyecto especificado y se convierte en algo construible. Su valor no está en abarcar todo, sino en seleccionar con precisión aquello que basta para validar el paradigma sin traicionarlo.

En este perfil, SIC ya puede ser archivo, parser, renderer, imagen resultante y prueba tangible de que una representación visual basada en instrucciones puede funcionar de forma real. Esa es la meta correcta para la primera implementación.

---

## 28. Resumen ejecutivo

El Perfil Mínimo Implementable v0.1 de SIC define un subconjunto del sistema compuesto por el header general, los chunks `META`, `PLTE`, `SYMB` y `CODE`, y un núcleo de instrucciones suficiente para representar imágenes estructuradas simples con color, gradientes, transformación, clipping y reutilización mediante símbolos.

Este perfil excluye intencionalmente patrones, ruido procedural, optimización avanzada y compilación general desde PNG. Su objetivo es permitir la creación del primer prototipo funcional de SIC con una complejidad razonable, manteniendo compatibilidad conceptual con la arquitectura completa del proyecto.

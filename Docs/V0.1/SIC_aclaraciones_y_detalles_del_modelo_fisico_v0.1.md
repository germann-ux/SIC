# SIC — Aclaraciones y Detalles del Modelo Físico v0.1

**Estado:** Borrador técnico complementario  
**Proyecto:** SIC — *Sucesión Image Codec*  
**Documento:** Aclaraciones y Detalles del Modelo Físico  
**Versión del documento:** 0.1  
**Idioma base:** Español  

---

## 1. Propósito del documento

Este documento formaliza decisiones de implementación física para la primera versión real de **SIC**, tomando como base los documentos ya definidos del proyecto y aterrizando su arquitectura a una solución concreta, limpia, escalable y mantenible.

Su función es aclarar cómo debe organizarse la implementación inicial del sistema, qué capas deben existir, qué contratos deben compartirse entre módulos, cómo se separa la semántica del formato y de la ejecución, y qué límites operativos deben imponerse para preservar determinismo, seguridad y consistencia.

Este documento **no reemplaza** a la especificación general, al modelo teórico, a la ISA, al formato `.sic` ni a la máquina de renderizado. Su propósito es actuar como puente entre esos documentos lógicos y una implementación física real.

---

## 2. Alcance de este documento

Este documento fija decisiones sobre:

- la estructura física recomendada de la solución,
- la separación entre contratos públicos, semántica interna, formato, validación, ejecución y renderizado,
- el modelo canónico de instrucciones consumible por el ecosistema,
- el tratamiento del color en tiempo de ejecución,
- la formalización del estado gráfico,
- los límites operativos de seguridad y protección contra abuso,
- el flujo de materialización desde archivo `.sic` hasta imagen raster,
- y las reglas de dependencia entre proyectos.

No fija aquí la serialización binaria detallada instrucción por instrucción, pues eso pertenece al documento del formato.

---

## 3. Relación con los documentos previos

Las decisiones aquí descritas deben entenderse como una consecuencia directa de lo ya definido en el proyecto:

1. La **Especificación General** separa explícitamente formato, ISA, máquina de ejecución, compilador y tooling como componentes distintos del ecosistema SIC.
2. El **Modelo Matemático y Teórico** define SIC como una representación ejecutable y no como una simple bolsa de datos raster.
3. La **ISA** define la semántica abstracta de las instrucciones, pero no obliga a que la representación interna de implementación coincida exactamente con su serialización externa.
4. La **Especificación del Formato `.sic`** distingue header, chunks, stream de instrucciones y recursos auxiliares.
5. La **Máquina de Renderizado** define fases lógicas separadas: validación, carga, inicialización, ejecución y finalización.

De ello se deduce que una implementación física correcta no debe mezclar indiscriminadamente estos niveles en un solo proyecto o conjunto de clases.

---

## 4. Principios rectores del modelo físico

La implementación física de SIC v0.1 debe respetar los siguientes principios.

### 4.1 Separación de responsabilidades

Las siguientes responsabilidades deben permanecer separadas:

- contratos compartidos,
- semántica interna,
- lectura y escritura de formato,
- validación,
- ejecución,
- rasterización,
- tooling de usuario.

### 4.2 Contrato público estable

Los módulos externos al núcleo semántico deben depender de un contrato público claro, predecible y cómodo de consumir desde C#.

### 4.3 Semántica rica interna

La representación interna usada para análisis, normalización y semántica puede ser más expresiva que el contrato público, siempre que permanezca encapsulada.

### 4.4 Runtime desacoplado del formato

El ejecutor no debe depender directamente de bytes crudos, chunks o parsing binario. Debe operar sobre una representación ya cargada y validada.

### 4.5 Renderer desacoplado del parser

La rasterización no debe conocer el archivo `.sic` ni sus chunks; debe recibir operaciones ya interpretadas por el runtime.

### 4.6 Validación por capas

Debe distinguirse entre:

- validación estructural del archivo,
- validación semántica del programa,
- y protección operativa en tiempo de ejecución.

### 4.7 Evolución controlada

La arquitectura física debe permitir ampliaciones futuras sin romper el núcleo mínimo implementable.

---

## 5. Decisión oficial sobre el contrato público canónico

### 5.1 Regla normativa

El **contrato público canónico de SIC v0.1** debe representarse mediante **records o contratos tipados en C#**, organizados alrededor de un modelo de:

- `opcode`,
- `payload` bien tipado,
- y recursos auxiliares materializados de forma explícita.

### 5.2 Justificación

Esta decisión permite:

- máxima interoperabilidad dentro del ecosistema .NET,
- consumo cómodo desde C# y desde F#,
- serialización y depuración más sencillas,
- contratos públicos más estables,
- menor fricción para herramientas, UI, CLI y tests,
- y menor acoplamiento a detalles internos de F#.

### 5.3 Representación interna diferenciada

La representación interna del núcleo semántico puede usar una **Discriminated Union de F#** para expresar con mayor riqueza:

- la naturaleza de cada instrucción,
- las reglas semánticas,
- la normalización,
- los análisis de dependencia,
- y las transformaciones internas del programa.

### 5.4 Regla de encapsulamiento

La DU de F# **no debe** ser el contrato principal de frontera para el resto de la solución. Debe permanecer como una representación interna del núcleo semántico o de módulos que conscientemente decidan trabajar con ella.

### 5.5 Mapeo obligatorio

Debe existir un mapeo explícito y controlado entre:

1. representación serializada del formato,
2. contrato público canónico en C#,
3. representación semántica interna en F#.

Este mapeo debe ser determinista y unidireccional o bidireccional según el caso de uso.

---

## 6. Modelo público canónico recomendado

La forma pública canónica del programa SIC debe organizarse alrededor de los siguientes conceptos.

### 6.1 Programa cargado

Un archivo SIC ya materializado debe convertirse en una estructura equivalente a:

- `SicProgram`
- `SicHeader`
- `SicMetadata` opcional
- `SicPalette` opcional
- colección de `SicSymbol`
- colección de `SicPattern`
- stream principal de `SicInstruction`

### 6.2 Instrucción pública

La instrucción pública debe seguir el patrón:

- `Opcode`
- `Payload`

Donde `Payload` es un contrato tipado y no una bolsa genérica opaca de bytes.

### 6.3 Payload bien tipado

Cada opcode debe tener un payload compatible con su semántica.

Ejemplos conceptuales:

- `ClearPayload`
- `FillRectPayload`
- `FillCirclePayload`
- `DrawSymbolPayload`
- `TranslatePayload`
- `SetClipRectPayload`

### 6.4 Restricción

El contrato público no debe usar payload dinámico sin tipo, diccionarios arbitrarios ni estructuras ambiguas para describir instrucciones.

---

## 7. Decisión oficial sobre el color en tiempo de ejecución

### 7.1 Regla normativa

El **runtime de SIC v0.1 debe recibir el color ya resuelto**.

### 7.2 Significado exacto

Esto implica que al entrar a la fase de ejecución:

- los colores directos RGBA ya están representados como color final consumible,
- los colores indexados por paleta ya fueron resueltos contra `PLTE`,
- y el runtime no necesita distinguir si el origen del color era paleta o color directo.

### 7.3 Beneficios

Esta decisión:

- simplifica el intérprete,
- reduce lógica condicional repetida en cada instrucción,
- desacopla la semántica de dibujo respecto al formato físico,
- facilita testing del runtime,
- y clarifica la frontera entre parsing/validación y ejecución.

### 7.4 Responsabilidad de resolución

La resolución de color debe ocurrir antes de la ejecución, preferentemente en una fase de materialización o normalización posterior a la validación estructural y previa al runtime.

### 7.5 Consecuencia arquitectónica

El runtime debe trabajar con una forma uniforme como `ResolvedColor`, `Rgba32` o equivalente, y no con el tipo dual “índice o RGBA”.

---

## 8. Formalización del estado gráfico

### 8.1 Regla normativa

Toda ejecución de SIC v0.1 debe sostenerse sobre un **estado gráfico explícito, tipado y snapshotable**.

### 8.2 Componentes mínimos obligatorios

El estado gráfico mínimo de la implementación física debe contener:

1. transformación activa,
2. clip activo,
3. profundidad de pila o referencia a pila de estados,
4. contexto de ejecución local necesario para consistencia,
5. límites y contadores operativos si forman parte del control del runtime.

### 8.3 Tipo recomendado

Debe existir una entidad equivalente a `GraphicState` o `SicGraphicState`.

### 8.4 Subcomponentes recomendados

Se recomienda separar:

- `Transform2D`
- `ClipRegion`
- `StateStack`
- `ExecutionCounters`

### 8.5 Estado inicial obligatorio

El estado inicial al comenzar la ejecución del chunk `CODE` debe ser equivalente a:

- transformación identidad,
- clip igual al canvas completo,
- pila vacía,
- contadores en cero,
- contexto listo para procesar instrucciones.

### 8.6 Snapshot semántico

La operación `PUSH_STATE` debe guardar un snapshot completo y coherente del estado gráfico relevante.

### 8.7 Restauración semántica

La operación `POP_STATE` debe restaurar exactamente el último snapshot guardado.

### 8.8 Prohibición

No debe implementarse el estado gráfico como un conjunto disperso de variables sueltas sin una entidad explícita que represente el contexto gráfico activo.

---

## 9. Modelo de límites operativos y protección contra abuso

### 9.1 Propósito

Aunque SIC v0.1 es finito y acotado por diseño, una implementación real debe protegerse de archivos defectuosos, maliciosos o patológicamente costosos.

### 9.2 Regla normativa

La implementación física debe contar con un modelo explícito de límites de ejecución, configurable por perfil o por entorno.

### 9.3 Tipo recomendado

Debe existir una entidad equivalente a `ExecutionLimits`.

### 9.4 Límites recomendados para v0.1

Se propone que la primera implementación incluya al menos los siguientes límites:

#### 9.4.1 Profundidad máxima de pila

- Nombre sugerido: `MaxStateStackDepth`
- Valor inicial sugerido: `256`

#### 9.4.2 Profundidad máxima de invocación de símbolos

- Nombre sugerido: `MaxSymbolCallDepth`
- Valor inicial sugerido: `64`

#### 9.4.3 Profundidad máxima de invocación de patrones

- Nombre sugerido: `MaxPatternExpansionDepth`
- Valor inicial sugerido: `64`

#### 9.4.4 Cantidad máxima total de instrucciones ejecutadas

- Nombre sugerido: `MaxInstructionExecutions`
- Valor inicial sugerido: `1_000_000`

#### 9.4.5 Tamaño máximo acumulado de expansión por patrones

- Nombre sugerido: `MaxPatternCellExecutions` o equivalente
- Valor inicial sugerido: configurable según entorno

#### 9.4.6 Cantidad máxima de símbolos

- Nombre sugerido: `MaxSymbolCount`
- Valor inicial sugerido: `65535` como techo teórico, con techo práctico configurable menor

#### 9.4.7 Cantidad máxima de patrones

- Nombre sugerido: `MaxPatternCount`
- Valor inicial sugerido: `65535` como techo teórico, con techo práctico configurable menor

#### 9.4.8 Tamaño máximo de canvas aceptado por perfil mínimo

- Nombre sugerido: `MaxCanvasPixels`
- Valor inicial sugerido: definir por implementación según memoria objetivo

### 9.5 Naturaleza de estos límites

Estos límites no redefinen la semántica ideal del estándar. Son protecciones operativas de implementación.

### 9.6 Política de error

Rebasar cualquiera de estos límites debe producir un error fatal de ejecución o validación operativa, nunca una degradación silenciosa.

---

## 10. Separación formal de capas del sistema

La implementación física de SIC v0.1 debe organizarse en capas explícitas.

### 10.1 Capa de contratos compartidos

Responsable de definir los tipos públicos consumibles por todos los módulos.

### 10.2 Capa semántica interna

Responsable del modelo rico interno, análisis semántico, normalización y reglas puras.

### 10.3 Capa de formato

Responsable de serializar y deserializar `.sic`, interpretando header, chunks y stream binario.

### 10.4 Capa de validación

Responsable de verificar coherencia estructural y semántica antes de la ejecución.

### 10.5 Capa de runtime

Responsable de ejecutar un programa ya cargado y validado.

### 10.6 Capa de renderizado

Responsable de rasterizar primitivas y mezclar resultados en el canvas.

### 10.7 Capa de tooling

Responsable de CLI, UI, inspección, debugging, benchmark y utilidades externas.

---

## 11. Estructura física recomendada de la solución

La solución física recomendada para SIC v0.1 es la siguiente:

```text
SIC/
├── src/
│   ├── Sic.Contracts/
│   ├── Sic.Core.FSharp/
│   ├── Sic.Format/
│   ├── Sic.Validation/
│   ├── Sic.Runtime/
│   ├── Sic.Rendering/
│   ├── Sic.Compiler/
│   ├── Sic.Cli/
│   └── Sic.UI/
│
├── tests/
│   ├── Sic.Contracts.Tests/
│   ├── Sic.Core.Tests/
│   ├── Sic.Format.Tests/
│   ├── Sic.Validation.Tests/
│   ├── Sic.Runtime.Tests/
│   ├── Sic.Rendering.Tests/
│   ├── Sic.Golden.Tests/
│   └── Sic.Integration.Tests/
│
├── docs/
├── samples/
└── assets/
```

---

## 12. Responsabilidad oficial de cada proyecto

### 12.1 `Sic.Contracts`

Debe contener:

- enums públicos,
- records y contratos de programa,
- modelos de color, geometría y recursos,
- resultados y errores públicos,
- interfaces de frontera.

Debe ser el punto de apoyo común del ecosistema.

### 12.2 `Sic.Core.FSharp`

Debe contener:

- DU interna de instrucciones,
- reglas semánticas,
- normalización,
- análisis estructural,
- funciones matemáticas,
- lógica pura de dominio.

### 12.3 `Sic.Format`

Debe contener:

- lectura y escritura binaria,
- parsing de header y chunks,
- materialización del stream,
- serializer/deserializer,
- utilidades de inspección del formato.

### 12.4 `Sic.Validation`

Debe contener:

- validación estructural,
- validación semántica,
- validación de referencias,
- validación de límites,
- reportes de error claros.

### 12.5 `Sic.Runtime`

Debe contener:

- intérprete,
- contexto de ejecución,
- estado gráfico,
- gestión de pila,
- invocación de símbolos y patrones,
- coordinación con renderer.

### 12.6 `Sic.Rendering`

Debe contener:

- canvas y buffer raster,
- rasterizadores de primitivas,
- clipping,
- gradients,
- compositing alfa,
- pipeline de píxeles,
- backend de render.

### 12.7 `Sic.Compiler`

Debe reservarse para la fase futura de compilación desde imágenes u otras entradas hacia SIC.

### 12.8 `Sic.Cli`

Debe proveer comandos como:

- validar,
- inspeccionar,
- renderizar,
- empaquetar,
- desempaquetar,
- comparar,
- ejecutar benchmarks.

### 12.9 `Sic.UI`

Debe concentrar:

- visor,
- inspector,
- editor,
- preview de render,
- exploración visual de programa y chunks.

---

## 13. Reglas de dependencia entre proyectos

### 13.1 Regla principal

Las dependencias deben fluir desde lo más abstracto y estable hacia lo más concreto.

### 13.2 Dependencias recomendadas

#### `Sic.Contracts`

No debe depender de los demás módulos del sistema.

#### `Sic.Core.FSharp`

Puede depender de `Sic.Contracts`.

#### `Sic.Format`

Debe depender de `Sic.Contracts`.

#### `Sic.Validation`

Debe depender de `Sic.Contracts` y puede depender de `Sic.Core.FSharp` y `Sic.Format` según sus validadores.

#### `Sic.Runtime`

Debe depender de `Sic.Contracts`, `Sic.Core.FSharp` y `Sic.Rendering`.

#### `Sic.Rendering`

Debe depender de `Sic.Contracts`.

#### `Sic.Compiler`

Puede depender de `Sic.Contracts`, `Sic.Core.FSharp`, `Sic.Format` y otros módulos según necesidad futura.

#### `Sic.Cli` y `Sic.UI`

Pueden depender de los módulos operativos necesarios, pero no deben contener lógica de dominio central duplicada.

### 13.3 Prohibición

No deben existir ciclos entre:

- formato,
- validación,
- runtime,
- renderizado,
- núcleo semántico.

---

## 14. Flujo oficial de materialización

El camino desde archivo `.sic` hasta imagen final debe dividirse de manera explícita.

### 14.1 Fase A: lectura de bytes

Entrada: bytes del archivo.

Salida: estructura parseada de header, chunks y payloads.

### 14.2 Fase B: validación estructural

Entrada: representación parseada.

Salida: archivo estructuralmente aceptado o rechazo explícito.

### 14.3 Fase C: materialización canónica

Entrada: representación parseada y válida.

Salida: `SicProgram` canónico consumible por el ecosistema.

### 14.4 Fase D: resolución y normalización

Entrada: `SicProgram` canónico.

Salida: programa listo para ejecución, con colores resueltos y recursos listos.

### 14.5 Fase E: validación semántica

Entrada: programa canónico normalizado.

Salida: programa semánticamente válido o error explícito.

### 14.6 Fase F: ejecución

Entrada: programa listo y validado.

Salida: secuencia de operaciones sobre backend de render y bitmap final.

---

## 15. Distinción normativa entre representaciones

La implementación física debe distinguir claramente al menos tres formas del programa.

### 15.1 Forma serializada

Es la forma binaria del archivo `.sic`.

### 15.2 Forma canónica pública

Es la representación tipada en C# compartida por el sistema.

### 15.3 Forma semántica interna

Es la representación rica de F# usada para análisis, normalización o ejecución interna avanzada.

### 15.4 Consecuencia

No debe asumirse que una sola estructura sirva igual de bien como:

- representación del archivo,
- API pública,
- semántica interna,
- y formato de ejecución.

---

## 16. Modelo del runtime

### 16.1 Regla normativa

El runtime debe operar sobre un programa ya cargado, resuelto y validado.

### 16.2 Prohibición

El intérprete no debe:

- parsear bytes,
- leer chunks crudos,
- resolver índices de paleta en cada instrucción,
- ni decidir por su cuenta reglas estructurales propias del formato.

### 16.3 Responsabilidad real del runtime

El runtime debe concentrarse en:

- recorrer instrucciones en orden,
- mantener `GraphicState`,
- aplicar transformaciones,
- gestionar pila,
- invocar símbolos y patrones,
- y delegar operaciones de dibujo al backend de renderizado.

---

## 17. Modelo del renderer

### 17.1 Regla normativa

El renderer debe ser un backend de rasterización y composición, no un parser del formato.

### 17.2 Responsabilidad

Su trabajo es:

- recibir primitivas ya interpretadas,
- rasterizarlas,
- aplicar clip,
- aplicar mezcla alfa,
- y escribir en el canvas.

### 17.3 Consecuencia

El renderer no debe depender del conocimiento de chunks `CODE`, `SYMB`, `PATT` o de la estructura binaria del archivo.

---

## 18. Modelo recomendado de contracts públicos

Se recomienda una organización equivalente a la siguiente:

```text
Sic.Contracts/
  Enums/
    SicOpcode.cs
    SicChunkType.cs
  Models/
    SicHeader.cs
    SicProgram.cs
    SicInstruction.cs
    SicGraphicState.cs
    SicPoint.cs
    SicRect.cs
    SicTransform.cs
    SicColor.cs
  Resources/
    SicPalette.cs
    SicSymbol.cs
    SicPattern.cs
  Payloads/
    ClearPayload.cs
    FillRectPayload.cs
    FillCirclePayload.cs
    DrawSymbolPayload.cs
    TranslatePayload.cs
    SetClipRectPayload.cs
  Results/
    SicError.cs
    SicResult.cs
```

Esto no es una lista cerrada, pero sí una guía oficial de organización.

---

## 19. Modelo recomendado del núcleo F#

Se recomienda una organización equivalente a la siguiente:

```text
Sic.Core.FSharp/
  Domain/
    InstructionSemantics.fs
    SemanticRules.fs
    Profiles.fs
  Math/
    Geometry.fs
    Transform.fs
    ColorMath.fs
  IR/
    CanonicalProgram.fs
    Normalization.fs
  Analysis/
    DependencyGraph.fs
    SymbolAnalysis.fs
    PatternAnalysis.fs
  Services/
    SemanticValidator.fs
    ProgramNormalizer.fs
```

La estructura exacta puede variar, pero debe preservar la separación entre análisis, matemática y reglas semánticas.

---

## 20. Perfil mínimo implementable desde el punto de vista físico

La primera implementación real debe enfocarse en un perfil mínimo físicamente sano, no en la cobertura inmediata de toda la ISA.

### 20.1 Instrucciones prioritarias

Se recomienda implementar primero:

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

### 20.2 Recursos prioritarios

Se recomienda soportar inicialmente:

- `META` opcional,
- `PLTE` opcional,
- `SYMB` opcional,
- `CODE` obligatorio.

### 20.3 Postergables en una fase temprana

Pueden diferirse inicialmente:

- `PATT`,
- `FILL_RADIAL_GRADIENT`,
- `STROKE_*`,
- `ROTATE`,
- `FILL_NOISE`,
- optimizaciones complejas,
- paralelización,
- antialiasing sofisticado.

---

## 21. Política de errores recomendada

### 21.1 Regla general

Toda capa debe producir errores explícitos y clasificados.

### 21.2 Separación recomendada

Se recomienda distinguir como mínimo:

- errores de parseo,
- errores estructurales,
- errores semánticos,
- errores de límites operativos,
- errores de renderizado.

### 21.3 Prohibición

No debe haber degradación silenciosa ni corrección implícita de archivos inválidos en v0.1.

---

## 22. Consecuencias prácticas de este modelo físico

Adoptar este modelo implica, de forma concreta, lo siguiente:

1. C# será la superficie pública estable del sistema.
2. F# será el espacio de mayor riqueza interna semántica.
3. El formato `.sic` no se confundirá con el runtime.
4. El runtime no se confundirá con el renderer.
5. La validación existirá como subsistema propio.
6. El color indexado dejará de contaminar la ejecución.
7. El estado gráfico quedará formalizado como entidad propia.
8. La solución podrá crecer hacia compilador, UI, benchmarks y perfiles futuros sin necesidad de rehacer el cimiento.

---

## 23. Conclusión general

El modelo físico de SIC v0.1 debe construirse como una arquitectura por capas con fronteras claras entre contrato público, semántica interna, formato, validación, ejecución y rasterización. Esta separación no es un lujo arquitectónico, sino una consecuencia directa de la naturaleza del proyecto: SIC es simultáneamente un formato, una ISA, una máquina de ejecución y un ecosistema de herramientas.

La decisión de usar **contrato público canónico en C#** y **representación interna rica en F#** permite obtener lo mejor de ambos mundos: interoperabilidad robusta y semántica expresiva. Del mismo modo, resolver el color antes del runtime y formalizar el estado gráfico como entidad explícita reduce complejidad accidental y mejora la claridad del sistema.

Con estas aclaraciones, SIC puede comenzar su implementación real sobre una base mucho más firme, coherente y extensible.

---

## 24. Resumen ejecutivo

SIC v0.1 debe implementarse con una arquitectura física por capas. El contrato público canónico será una representación tipada en **C#** basada en `opcode + payload`, mientras que la representación interna semántica podrá expresarse como **Discriminated Union en F#**. El color deberá llegar **ya resuelto** al runtime, y el estado gráfico deberá formalizarse como una entidad explícita, snapshotable y restaurable.

La solución recomendada separa contratos, núcleo semántico, formato, validación, runtime, renderizado, CLI y UI. Además, incorpora límites operativos claros para evitar abuso y mantener el sistema seguro y determinista. Este documento establece, por tanto, la base física recomendada para llevar SIC del diseño lógico a una implementación real.

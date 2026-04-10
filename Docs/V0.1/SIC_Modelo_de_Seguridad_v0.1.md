# SIC — Modelo de Seguridad v0.1

**Estado:** Borrador técnico inicial  
**Nombre oficial del proyecto:** SIC — *Sucesión Image Codec*  
**Documento:** Modelo de Seguridad  
**Versión del documento:** 0.1  
**Idioma base:** Español  

---

## 1. Propósito del documento

Este documento define el **Modelo de Seguridad de SIC v0.1**. Su objetivo es establecer los principios, límites, vectores de riesgo, reglas de validación y protecciones operativas necesarias para que SIC permanezca fiel a su naturaleza de sistema **determinista, acotado y seguro**.

La existencia de este documento es obligatoria por una razón simple: SIC no es solo un archivo, sino una representación visual **ejecutable en sentido acotado**. En consecuencia, su seguridad no depende únicamente de la integridad del formato binario, sino también de:

- la semántica del lenguaje,
- la máquina de renderizado,
- la materialización de recursos,
- la ejecución del runtime,
- y las decisiones del compilador.

Este documento fija el marco para proteger el sistema sin traicionar su identidad.

---

## 2. Rol del modelo de seguridad dentro del proyecto

El modelo de seguridad de SIC existe para preservar los principios no negociables ya establecidos por el proyecto:

- **determinismo**,  
- **acotamiento**,  
- **serialización clara**,  
- **separación de capas**,  
- y **especialización honesta**.

La **Especificación General** ya establece que SIC no debe permitir ejecución arbitraria. La **ISA** ya restringe el lenguaje a operaciones declarativas y finitas. La **Máquina de Renderizado** ya impone ejecución secuencial determinista. El **Formato `.sic`** ya define estructuras concretas, y el documento de **Aclaraciones y Detalles del Modelo Físico** ya propone límites operativos y capas separadas. Este documento toma todo eso y lo convierte en una política de seguridad explícita. fileciteturn2file5 fileciteturn2file1 fileciteturn2file4 fileciteturn2file0 fileciteturn2file6

---

## 3. Principio rector de seguridad

El principio rector del sistema puede expresarse así:

> SIC debe ser lo suficientemente expresivo para describir imágenes estructuradas, pero no lo suficientemente abierto como para convertirse en un entorno arbitrario de ejecución.

Ese principio implica que la seguridad no es un añadido posterior. En SIC, la seguridad forma parte del diseño del lenguaje mismo.

---

## 4. Objetivos del modelo de seguridad

El modelo de seguridad v0.1 debe cumplir, como mínimo, los siguientes objetivos:

1. impedir ejecución arbitraria de código,
2. impedir semánticas ambiguas o abiertas,
3. evitar loops o expansiones no acotadas,
4. proteger al parser frente a entradas corruptas,
5. proteger al runtime frente a programas patológicos,
6. proteger al renderer frente a cargas abusivas,
7. garantizar reproducibilidad del resultado,
8. y formalizar políticas de fallo explícitas.

---

## 5. Supuestos de amenaza

Para definir correctamente la seguridad de SIC, se asumen los siguientes escenarios de amenaza.

### 5.1 Archivo malformado

Un archivo `.sic` puede estar dañado, truncado, inconsistente o construido con intención de romper el parser o el validador.

### 5.2 Archivo malicioso pero estructuralmente válido

Un archivo puede ser formalmente correcto en su estructura binaria, pero diseñado para forzar:

- consumo excesivo de CPU,
- consumo excesivo de memoria,
- crecimiento explosivo de expansión,
- profundidad de llamadas patológica,
- o rutas raras del renderer.

### 5.3 Uso accidental inseguro por herramientas legítimas

Incluso sin intención maliciosa, un compilador o editor puede producir un programa que, aunque válido, sea impráctico o peligroso para una implementación concreta si no existen límites operativos.

### 5.4 Diferencias entre implementaciones

Si el sistema no define reglas claras, dos implementaciones podrían divergir semánticamente, abriendo espacio a resultados impredecibles o inconsistentes.

---

## 6. Naturaleza del riesgo en SIC

SIC no comparte exactamente los mismos riesgos que un lenguaje de propósito general ni los de un formato puramente estático.

### 6.1 No es un ejecutable general

SIC no debe permitir:

- llamadas al sistema,
- acceso a archivos,
- acceso a red,
- reflexión,
- carga dinámica de código,
- ni evaluación de expresiones arbitrarias.

### 6.2 Sí es un sistema ejecutable acotado

SIC sí ejecuta una secuencia de instrucciones que:

- modifican estado,
- invocan símbolos,
- expanden patrones,
- y producen un resultado visual.

Por tanto, sus riesgos principales no son los de RCE tradicional, sino los de:

- abuso estructural,
- consumo excesivo,
- ambigüedad semántica,
- explosión combinatoria,
- y negación de servicio lógica.

---

## 7. Principios no negociables de seguridad

### 7.1 Determinismo total

Un mismo archivo válido bajo una misma versión y perfil debe producir el mismo resultado visual. No se permite dependencia de:

- tiempo del sistema,
- reloj,
- hardware específico,
- orden de hilos,
- semilla aleatoria implícita,
- ni fuentes externas no declaradas.

### 7.2 Finitud operativa

Todo programa SIC válido debe ejecutarse de forma finita dentro de límites razonables.

### 7.3 Lenguaje cerrado

El conjunto de instrucciones admitido debe ser cerrado y explícito. No se permiten opcodes semánticamente abiertos.

### 7.4 Datos tipados

Los payloads deben ser fuertemente tipados. No se permiten payloads dinámicos arbitrarios que cambien semántica fuera del contrato del formato.

### 7.5 Fallo explícito

Toda inconsistencia o rebase de límites debe producir error explícito, nunca corrección silenciosa.

---

## 8. Superficie de ataque del sistema

El sistema SIC presenta, como mínimo, las siguientes superficies de riesgo:

1. **parsing binario**
2. **materialización canónica**
3. **validación estructural**
4. **validación semántica**
5. **runtime**
6. **renderer**
7. **compilador**
8. **tooling auxiliar**
9. **dataset o recursos externos de benchmark**

Cada una requiere protecciones específicas.

---

## 9. Seguridad del formato binario

### 9.1 Header inválido

El parser debe rechazar inmediatamente:

- `Magic` incorrecto,
- versión no soportada,
- tamaño de header incoherente,
- dimensiones nulas,
- campos reservados no válidos según el modo estricto aplicable.

### 9.2 Chunks truncados o incoherentes

El parser debe verificar que:

- `ChunkLength` no desborde el archivo,
- el tamaño declarado coincida con los bytes disponibles,
- y no exista lectura fuera de rango.

### 9.3 CRC

Si el chunk declara CRC distinto de cero, una implementación que soporte verificación de integridad debe fallar si el checksum no coincide.

### 9.4 Chunks desconocidos

Los chunks desconocidos solo pueden tolerarse si no son críticos. Si son críticos y no reconocidos, el archivo debe rechazarse.

### 9.5 Instrucciones inválidas

Dentro de todo stream:

- `Opcode` desconocido debe invalidar el archivo,
- `PayloadLength` incoherente debe invalidar el archivo,
- y el parser nunca debe intentar “adivinar” o recuperar semántica.

---

## 10. Seguridad de tipos y payloads

### 10.1 Regla general

Cada instrucción debe tener una forma binaria única y un payload exactamente interpretable.

### 10.2 Prohibición de decodificación laxa

No debe permitirse:

- reinterpretar payloads con tamaños distintos,
- inferir tipos por contexto ambiguo,
- ni aceptar datos sobrantes dentro de un payload.

### 10.3 Números no finitos

Todo `Float32` con:

- `NaN`,
- `+Infinity`,
- `-Infinity`

debe invalidar el archivo o la instrucción correspondiente, según la capa de validación aplicable. Esta regla ya quedó asentada por el formato y debe mantenerse como política de seguridad. fileciteturn2file0

### 10.4 Índices de paleta

Todo índice fuera de rango debe tratarse como error fatal.

---

## 11. Seguridad semántica del lenguaje

### 11.1 No Turing-completitud

SIC v0.1 no debe ser Turing-completo ni aproximarse a ello por acumulación accidental de características.

### 11.2 No loops generales

El lenguaje no debe contener bucles arbitrarios.

### 11.3 No expresiones abiertas

No se permiten expresiones matemáticas libres evaluables en tiempo de ejecución fuera de lo ya definido por instrucciones cerradas del sistema.

### 11.4 No código incrustado

No se permite incluir:

- scripts,
- bytecode de terceros,
- callbacks,
- expresiones interpretables externas,
- shaders arbitrarios,
- ni plugins ejecutables dentro del archivo.

### 11.5 Enum cerrado

Las instrucciones como `FILL_NOISE` solo pueden usar tipos de ruido explícitamente definidos por el perfil. Valores no reconocidos invalidan el archivo. fileciteturn2file0 fileciteturn2file1

---

## 12. Seguridad del modelo de recursos

### 12.1 Símbolos

Los símbolos deben estar completamente definidos antes de su uso y no pueden generar referencias circulares no finitas.

### 12.2 Patrones

Los patrones deben expandirse de forma finita y determinista.

### 12.3 Reutilización segura

La reutilización estructural es deseable, pero no debe convertirse en puerta a recursión patológica.

### 12.4 Política normativa sobre circularidad

En v0.1 deben rechazarse explícitamente:

- ciclos de símbolos,
- ciclos de patrones,
- ciclos mixtos símbolo–patrón

si implican expansión potencialmente no finita o semántica no resuelta.

---

## 13. Seguridad del runtime

### 13.1 Responsabilidad del runtime

El runtime debe asumir que opera sobre un programa ya materializado y validado, pero aun así debe protegerse de:

- profundidad excesiva,
- expansión patológica,
- cantidades excesivas de instrucciones efectivamente ejecutadas,
- y estados imposibles.

### 13.2 `POP_STATE` con pila vacía

Debe tratarse como error fatal, nunca como no-op.

### 13.3 Recursos inexistentes

Toda referencia a símbolo o patrón inexistente debe invalidar la ejecución.

### 13.4 Rebase de contadores

Si el runtime mantiene contadores de ejecución, cualquier rebase de límites configurados debe abortar la ejecución.

### 13.5 Orden de ejecución

El runtime no debe reordenar libremente instrucciones si eso altera la semántica declarada del programa.

---

## 14. Seguridad del renderer

### 14.1 Naturaleza del riesgo en el renderer

El renderer puede sufrir abuso por:

- figuras gigantes,
- regiones excesivas,
- degradados sobre áreas enormes,
- expansión repetitiva,
- o inputs pensados para maximizar trabajo de rasterización.

### 14.2 Principio

El renderer debe limitarse a rasterizar primitivas ya interpretadas, pero debe estar protegido por límites operativos del entorno.

### 14.3 Área de dibujo

Se recomienda vigilar la cantidad total de píxeles afectados estimados por ciertas operaciones, especialmente en contextos de imágenes grandes.

### 14.4 Antialiasing

Si existe antialiasing, su implementación no debe introducir:

- no determinismo,
- dependencia del hardware,
- ni rutas con complejidad explosiva no controlada.

### 14.5 Mezcla

La mezcla `source-over` debe ser estable y definida. No deben existir modos alternativos implícitos.

---

## 15. Límites operativos obligatorios

El modelo físico ya recomendó límites como parte del runtime. Aquí se elevan a política de seguridad explícita. fileciteturn2file6

### 15.1 Profundidad máxima de pila

Debe existir un límite configurable equivalente a `MaxStateStackDepth`.

### 15.2 Profundidad máxima de llamadas a símbolos

Debe existir un límite equivalente a `MaxSymbolCallDepth`.

### 15.3 Profundidad máxima de expansión de patrones

Debe existir un límite equivalente a `MaxPatternExpansionDepth`.

### 15.4 Máximo total de instrucciones ejecutadas

Debe existir un límite equivalente a `MaxInstructionExecutions`.

### 15.5 Máximo total de expansión de patrones

Debe existir un límite equivalente a `MaxPatternCellExecutions` o similar.

### 15.6 Máximo tamaño de canvas

Debe existir un límite equivalente a `MaxCanvasPixels`.

### 15.7 Máximo número de recursos

Debe existir límite práctico para:

- `MaxSymbolCount`
- `MaxPatternCount`

### 15.8 Política de fallo

Rebasar cualquiera de estos límites debe producir error explícito.

---

## 16. Validación por capas como política de seguridad

El sistema debe validar en capas separadas.

### 16.1 Capa 1 — Validación estructural

Comprueba:

- header,
- chunks,
- tamaños,
- CRC opcional,
- layout de instrucciones,
- payloads bien formados.

### 16.2 Capa 2 — Validación semántica

Comprueba:

- referencias existentes,
- parámetros válidos,
- restricciones geométricas,
- no circularidad prohibida,
- opcodes admitidos,
- y consistencia del programa.

### 16.3 Capa 3 — Validación operativa

Comprueba:

- límites de ejecución,
- profundidad máxima,
- presupuesto de instrucciones,
- tamaño máximo de canvas,
- y cualquier protección del entorno real.

### 16.4 Regla general

Una capa no debe asumir que otra resolverá silenciosamente sus errores.

---

## 17. Política de errores

### 17.1 Regla general

Toda falla de seguridad debe producir un error explícito y clasificable.

### 17.2 Categorías mínimas recomendadas

Se recomienda distinguir al menos:

- `ParseError`
- `StructuralValidationError`
- `SemanticValidationError`
- `OperationalLimitError`
- `RenderError`

### 17.3 Prohibición de recuperación silenciosa

En v0.1 no debe haber “reparación automática” de archivos inválidos.

### 17.4 Rechazo como salida válida

Rechazar un archivo o programa es un resultado correcto cuando se violan las reglas del sistema.

---

## 18. Seguridad del compilador

### 18.1 Naturaleza del riesgo

El compilador también es superficie de ataque, especialmente ante:

- imágenes enormes,
- segmentación explosiva,
- número excesivo de candidatos,
- y loops analíticos costosos.

### 18.2 Límites del compilador

El compilador debe trabajar con límites explícitos sobre:

- tamaño máximo de entrada,
- tiempo máximo de compilación,
- número máximo de regiones,
- número máximo de candidatos,
- y memoria máxima de trabajo.

### 18.3 Política de rechazo

Si una entrada excede esos límites, el compilador debe rechazarla o abortar el proceso de forma explícita. Esto ya se alineó con la especificación del compilador y debe verse también como parte del modelo de seguridad. fileciteturn2file8

### 18.4 No asumir bondad de entrada

Una imagen PNG no debe tratarse como “segura” solo por ser imagen. También puede ser vector de carga patológica.

---

## 19. Seguridad del tooling

### 19.1 CLI

La CLI no debe ejecutar archivos SIC sin pasar por validación.

### 19.2 UI o visor

La UI no debe asumir que un archivo cargado es confiable. Debe usar exactamente la misma ruta de validación que el resto del sistema.

### 19.3 Benchmarks

El sistema de benchmarking debe registrar fallos y rechazos, no ocultarlos, porque también forman parte del análisis de seguridad y robustez. fileciteturn2file9

### 19.4 Herramientas de inspección

Las herramientas de inspección no deben reinterpretar estructuras inválidas para “mostrar algo” de forma ambigua.

---

## 20. Seguridad y determinismo del ruido procedural

### 20.1 Caso especial

`FILL_NOISE` es la instrucción con más riesgo potencial de no determinismo en v0.1.

### 20.2 Restricción normativa

El resultado del ruido debe depender exclusivamente de:

- tipo de ruido,
- semilla,
- región,
- escala,
- intensidad,
- y reglas formales del perfil.

### 20.3 Prohibición

No se permite:

- uso de RNG implícito,
- dependencia del reloj,
- dependencia del orden de ejecución multihilo,
- ni tablas ocultas no versionadas.

### 20.4 Implementación

Se recomienda encapsular el ruido en funciones puras y testeables.

---

## 21. Seguridad del modelo de color

### 21.1 Resolución previa del color

El modelo físico ya fijó que el runtime debe recibir color ya resuelto. Esta decisión también es una medida de seguridad: reduce ambigüedad y minimiza lógica peligrosa repetida dentro del intérprete. fileciteturn2file6

### 21.2 Paleta

Toda paleta debe estar completamente cargada y validada antes de la ejecución.

### 21.3 Consistencia

No debe haber rutas distintas de resolución que produzcan resultados semánticos divergentes.

---

## 22. Seguridad del estado gráfico

### 22.1 Estado explícito

El estado gráfico debe existir como entidad propia, tipada y snapshotable. Esto no solo mejora arquitectura; también reduce errores de ejecución y estados imposibles. fileciteturn2file6

### 22.2 Integridad de snapshots

`PUSH_STATE` y `POP_STATE` deben operar sobre snapshots coherentes, no sobre referencias parciales que puedan quedar corruptas.

### 22.3 Prohibición de estado implícito disperso

No debe repartirse la semántica del estado gráfico entre múltiples variables inconexas sin una representación central.

---

## 23. Conformidad segura mínima

Una implementación de SIC v0.1 solo debe declararse segura en sentido mínimo si cumple, al menos, con lo siguiente:

1. valida header y chunks correctamente,
2. rechaza instrucciones desconocidas,
3. rechaza valores no finitos,
4. protege índices de paleta,
5. protege límites de ejecución,
6. protege profundidad de pila y llamadas,
7. rechaza circularidad no permitida,
8. mantiene determinismo del renderer,
9. no permite ejecución arbitraria,
10. y falla explícitamente ante inconsistencias.

---

## 24. Casos mínimos de prueba de seguridad

Se recomienda que toda implementación tenga al menos una batería mínima de pruebas de seguridad.

### 24.1 Caso A — Header inválido

Debe ser rechazado.

### 24.2 Caso B — Chunk truncado

Debe ser rechazado.

### 24.3 Caso C — Opcode desconocido

Debe ser rechazado.

### 24.4 Caso D — `Float32` no finito

Debe ser rechazado.

### 24.5 Caso E — Índice de paleta fuera de rango

Debe ser rechazado.

### 24.6 Caso F — `POP_STATE` con pila vacía

Debe fallar.

### 24.7 Caso G — Símbolo inexistente

Debe fallar.

### 24.8 Caso H — Circularidad de símbolos

Debe ser detectada y rechazada.

### 24.9 Caso I — Exceso de profundidad

Debe activar límite operativo.

### 24.10 Caso J — Exceso de instrucciones ejecutadas

Debe activar aborto controlado.

---

## 25. Lo que este modelo no pretende hacer

Este documento no pretende convertir SIC en una plataforma de seguridad generalista ni en un sandbox complejo de propósito universal. Su objetivo es mucho más específico:

> preservar que SIC siga siendo un lenguaje visual acotado, validable y ejecutable con seguridad razonable.

Eso es suficiente y correcto para la naturaleza del proyecto.

---

## 26. Conclusión general

La seguridad en SIC no puede depender únicamente de checks superficiales del archivo. Dado que SIC es una representación visual ejecutable en sentido acotado, su seguridad emerge de varias decisiones simultáneas: lenguaje cerrado, semántica determinista, validación por capas, límites operativos, estado gráfico explícito, runtime desacoplado del formato y rechazo honesto ante condiciones inválidas.

Ese conjunto de decisiones no es opcional. Es parte esencial de la identidad técnica de SIC. Si el sistema pierde esos límites, deja de ser un códec estructural elegante y se convierte en algo más frágil, ambiguo y peligroso.

---

## 27. Resumen ejecutivo

El modelo de seguridad de SIC v0.1 establece que el sistema debe permanecer determinista, finito, acotado y libre de ejecución arbitraria. Para ello exige validación estructural y semántica por capas, límites operativos explícitos, protección contra circularidad, rechazo de valores no finitos, control de recursos, control del runtime y políticas de fallo explícitas.

La seguridad en SIC no es un módulo externo ni una mejora futura; forma parte del diseño del lenguaje, del formato y del runtime desde su base. Eso permite que SIC evolucione como un sistema serio, controlado y técnicamente confiable.

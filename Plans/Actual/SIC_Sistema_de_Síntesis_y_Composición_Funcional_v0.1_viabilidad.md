> **ANÁLISIS HISTÓRICO (2026-08-09):** sus alternativas de perfil separado y contrato congelado fueron reemplazadas por ADR-0003. Se conserva como evidencia, no como restricción. Véase [`Docs/Future/SIC_Estado_Actual.md`](../../Docs/Future/SIC_Estado_Actual.md).

# Estudio de viabilidad — Sistema de Síntesis y Composición Funcional v0.1

**Plan evaluado:** `SIC_Sistema_de_Síntesis_y_Composición_Funcional_v0.1.md`  
**Código de referencia:** rama actual, SIC Exact Core v0.1 sobre .NET 8  
**Fecha del análisis:** 2026-08-03  
**Dictamen:** **viable como línea experimental incremental; no viable todavía como extensión serial normativa**

## 1. Resumen ejecutivo

La propuesta es compatible con la dirección arquitectónica de SIC: mantiene un lenguaje cerrado, separa descubrimiento en compilación de ejecución validada, exige presupuestos y hace competir al candidato funcional por tamaño, fidelidad y coste. El repositorio ya aporta una base útil: candidatos de síntesis intercambiables, serialización y recarga canónica, validación previa, render de verificación, límites operativos, selector por tamaño medido y benchmarking reproducible.

Sin embargo, esa compatibilidad es **conceptual**, no una capacidad ya implementada. Hoy no existen segmentación ni extracción de contornos, IR funcional, ajuste paramétrico, modelo de error aproximado, recursos funcionales en el contrato, chunk `FUNC`, opcodes funcionales, validador/evaluador funcional ni contabilidad de trabajo por nodo y muestra. El compilador opera sobre el raster completo, sus tres passes producen programas completos Exact Core y solo acepta coincidencia RGBA8 exacta. Por ello, el plan no puede implementarse correctamente empezando por la serialización o añadiendo opcodes al enum actual.

La ruta defendible es:

1. sanear y congelar una especificación experimental mínima;
2. construir primero un laboratorio interno sin tocar formato, ISA, runtime ni renderer estables;
3. demostrar utilidad con candidatos simples y mediciones frente a primitivas, PNG y WebP;
4. introducir una IR tipada y presupuestada solo si el prototipo supera umbrales;
5. crear proyectos experimentales separados para evaluación y rasterización;
6. diseñar un perfil/versionado binario únicamente tras cerrar semántica numérica, antialiasing, error y seguridad.

El primer objetivo no debe ser el componedor completo descrito en el plan. Debe ser un **vertical slice acotado**: ajuste de línea/cuadrática y SDF de círculo, rasterizador de referencia separado, cuantización previa a verificación y reporte de coste/error. Esto valida las hipótesis decisivas con poco acoplamiento.

## 2. Alcance y método

Este estudio contrasta las fases y contratos propuestos con:

- los contratos públicos y límites de `SIC.Contracts`;
- el mecanismo de passes y selección de candidatos de `SIC.Compiler`;
- parser y serializer de `SIC.Format`;
- validación semántica de `SIC.Validation`;
- normalización y pipeline de `SIC.Runtime`;
- rasterización de `SIC.Rendering`;
- preselección y arbitraje de `SIC.Selection`;
- métricas y corpus de `SIC.Benchmarking` y `benchmarks/`;
- las garantías congeladas por `SIC Exact Core v0.1`.

Se consideran cuatro niveles distintos de viabilidad:

| Nivel | Pregunta | Resultado |
|---|---|---|
| Conceptual | ¿Respeta la identidad declarativa, finita y selectiva de SIC? | **Sí** |
| Prototipo interno | ¿Puede experimentarse sin cambiar el formato estable? | **Sí, con trabajo moderado** |
| Integración en el compilador | ¿Puede competir hoy como otro pass? | **Parcialmente; falta composición regional y calidad aproximada** |
| Perfil serial interoperable | ¿Está suficientemente especificado para emitir y ejecutar `FUNC`? | **No** |

## 3. Línea base realmente implementada

### 3.1 Fortalezas reutilizables

1. **Frontera de síntesis extensible.** `ISicSynthesisPass` recibe un `SicImage` canónico y devuelve aplicabilidad, programa, estimación y motivo. `SicRasterCompiler` ejecuta una lista inyectable de passes con nombres únicos. Un prototipo funcional puede vivir inicialmente detrás de una interfaz hermana o, para candidatos Exact Core completos, detrás de la interfaz existente.
2. **Competencia basada en artefactos reales.** Cada candidato aplicable se serializa, vuelve a cargar, valida y renderiza; solo después se compara por bytes. Esto implementa una versión estricta y auditable del principio de competencia del plan.
3. **Rechazo seguro.** Un candidato inválido o inexacto aparece en el reporte y no puede ganar. El selector compara bytes medidos y conserva PNG/WebP como alternativas.
4. **Capas separadas.** Contratos, formato, validación, runtime, rendering, compiler, selection y benchmarking son proyectos distintos. Es posible aislar el experimento sin contaminar Exact Core.
5. **Defensa en profundidad.** Ya hay límites de canvas, chunks, payload, instrucciones, estado, recursos e invocaciones; parser defensivo; validación de finitud para payloads implementados; y límite dinámico de instrucciones ejecutadas.
6. **Infraestructura de medición.** El benchmark registra tamaño, tiempo de compilación/render, asignaciones, throughput, fidelidad y hashes. Es una buena base, aunque necesita generalizar su noción de fidelidad y añadir trabajo funcional.

### 3.2 Restricciones de la implementación actual

| Área | Estado actual | Consecuencia para el plan |
|---|---|---|
| Unidad de análisis | Raster RGBA8 completo | No existen regiones/máscaras/contornos sobre los que operar |
| Passes incluidos | Rectángulos fusionados, gradiente lineal exacto y patrón periódico exacto | No hay registro de familias ni fitting genérico |
| Resultado de un pass | `SicProgram` completo | No se pueden mezclar candidatos por región ni componer una solución híbrida |
| Aceptación | Igualdad exacta de dimensiones y bytes RGBA8 | No existe umbral perceptual ni Pareto tamaño-error-runtime |
| Selección interna | Menor longitud serial entre candidatos exactos | Ignora tiempo de render, complejidad, estabilidad y memoria |
| Contrato del programa | Instrucciones, símbolos, paleta y patrones | No existe tabla de funciones |
| Formato | Orden canónico `PLTE`/`SYMB`/`PATT`/`CODE` | `FUNC` no tiene ubicación, cardinalidad ni flags definidos |
| ISA implementada | Subconjunto de opcodes existentes | No hay opcodes funcionales ni payloads tipados |
| Evaluación | Switch por payload gráfico | No hay máquina de evaluación de DAG tipado |
| Seguridad | Presupuestos por recursos/instrucciones | No hay work units por nodo × muestra ni análisis estático funcional |
| Selector | Features globales simples y tamaño final medido | No estima potencial funcional regional |

### 3.3 Evidencia empírica disponible

El benchmark de referencia confirma dos hechos importantes:

- la selección multi-candidato puede producir mejoras grandes frente a PNG en imágenes sintéticas estructuradas;
- WebP lossless gana los 9 casos del corpus actual, y SIC pierde de forma marcada en fotografía y ruido.

Esto no invalida el perfil funcional, pero eleva el listón: no basta con ganar a polígonos o a la estrategia de rectángulos. El experimento debe demostrar mejora en el frente **SIC funcional vs mejor SIC convencional vs PNG vs WebP**, por clase de imagen. También debe evitar extrapolar los tiempos del harness Python al runtime .NET.

## 4. Correspondencia entre el plan y el código

### 4.1 Elementos directamente alineados

| Propuesta | Soporte actual | Juicio |
|---|---|---|
| El compilador descubre; el renderer ejecuta | Pipeline ya separado | **Alineado** |
| Candidatos compiten y pueden rechazarse | `ISicSynthesisPass` + reportes + elección por bytes | **Alineado, pero el coste es incompleto** |
| Verificación por render | Recarga, validación y comparación RGBA8 | **Muy alineado** |
| Perfil desactivable | Passes inyectables y proyectos separados | **Alineado** |
| Recurso reutilizable | Precedente en símbolos y patrones | **Patrón arquitectónico reutilizable** |
| Bounds y clipping | Estado gráfico y clipping existentes | **Reutilizable con semántica adicional** |
| Presupuestos operativos | `SicConstants`, validator y renderer | **Base existente, no suficiente** |
| Benchmark reproducible | Runner .NET y harness de referencia | **Alineado** |

### 4.2 Elementos que requieren refactor previo

#### Candidatos regionales e híbridos

El contrato actual exige que cada pass sintetice el canvas completo. Para la representación híbrida del plan hace falta separar:

- `SicAnalysisRegion` o máscara/dominio;
- candidato regional independiente de `SicProgram`;
- compositor de candidatos no solapados o con orden alfa explícito;
- emisor final de un único programa;
- verificador tanto regional como global.

No conviene ampliar `ISicSynthesisPass` de forma incompatible. Debe mantenerse para Exact Core y crear contratos internos nuevos, adaptando al final un conjunto de candidatos regionales a un pass completo.

#### Calidad aproximada

`SicRasterCompiler` solo reconoce `Exact`. Para admitir las funciones propuestas debe modelar explícitamente:

- política `Exact` frente a `BoundedLossy`;
- MAE por canal, error máximo, píxeles distintos y métricas de cobertura/contorno;
- tratamiento de alfa en espacio de color definido;
- umbrales por perfil y por clase;
- dominancia de Pareto antes de aplicar pesos;
- verificación después de cuantizar exactamente lo que se emitiría.

Sin esta separación, una función aproximada nunca será aceptada o, peor, podría compararse de forma engañosa con codecs lossless.

#### Modelo de coste

Hoy gana el menor número de bytes entre candidatos exactos. El `Elapsed` reportado no interviene en selección y no se mide coste de evaluación. Antes de implementar el objetivo `J(f)` se necesitan unidades y reglas reproducibles. Se recomienda:

1. descartar por restricciones duras de seguridad, error y estabilidad;
2. mantener un frente de Pareto `(bytes, error, renderWork, compileWork)`;
3. elegir dentro del frente según un perfil con pesos versionados;
4. reportar siempre componentes crudos además del score.

Esto evita que pesos arbitrarios oculten regresiones.

### 4.3 Elementos enteramente nuevos

- extracción de regiones, máscaras y contornos;
- IR/DAG funcional tipado, canonicalización y hashing estructural;
- registro cerrado de familias;
- inicialización y optimización paramétrica acotadas;
- análisis residual y composición progresiva;
- evaluación funcional determinista;
- rasterización de curvas/campos y antialiasing normativo;
- serialización y carga de recursos `FUNC`;
- validación estructural, tipada, numérica y de presupuestos;
- features funcionales del selector;
- corpus funcional con oráculos y casos adversariales.

## 5. Bloqueadores de especificación

No debe comenzar la fase serial mientras estos puntos sigan abiertos.

### 5.1 Identidad y negociación del perfil

El header actual congela versión 0.1 y flags conocidos. El plan dice que `FUNC` sería crítico y que consumidores sin soporte deben rechazarlo, lo cual es correcto, pero no define cómo un consumidor compatible distingue Exact Core de Functional Experimental. Debe elegirse una estrategia explícita:

- nueva versión de formato;
- profile identifier obligatorio en un chunk previo;
- o variante separada de magic/version.

Un simple flag global no basta si la semántica de opcodes, matemáticas y rasterización puede evolucionar. Tampoco deben reutilizarse opcodes que la ISA amplia ya haya reservado sin revisar la especificación canónica.

### 5.2 Layout de `FUNC`

El esquema conceptual omite, como mínimo:

- tamaño y versión de cada registro;
- representación exacta y orden de nodos;
- índices, aridad y forward references;
- codificación de tipos, parámetros y constantes;
- endianness y alineación;
- orden y unicidad de recursos;
- ubicación canónica respecto a paleta, símbolos, patrones y `CODE`;
- CRC y multiplicidad de chunks;
- referencias desde símbolos/patrones y reglas de ciclos cruzados;
- límites de longitud derivados de `u16` y del payload general;
- reglas de canonicalización binaria.

Además, `FunctionId: u16` limita a 65 535 recursos, pero el ejemplo de perfil propone 256. El límite normativo y el operacional deben distinguirse.

### 5.3 Semántica numérica

El uso de `f32`, seno, coseno, raíz, potencia y división segura no produce por sí solo resultados interoperables. Deben fijarse:

- puntos exactos de redondeo y si los intermedios son `f32` o mayor precisión;
- comportamiento de subnormales y cero con signo;
- aproximaciones normativas de trascendentales o tolerancia de conformidad;
- conversión coordenada-píxel y centros de muestra;
- saturación y conversión final a RGBA8;
- orden exacto de evaluación del DAG;
- prohibición o resultado total de cada dominio inválido.

Para un primer perfil interoperable se recomienda **excluir trigonometría y potencia**, usar operaciones algebraicas totales con redondeo definido y posponer curvas sinusoidales al laboratorio no normativo.

### 5.4 Rasterización y antialiasing

El plan enumera alternativas, pero no selecciona una. Cobertura binaria, supersampling y SDF generan imágenes diferentes. Deben fijarse patrón de submuestras, fill rule, bordes inclusivos, grosor, joins/caps de curvas, subdivisión, clipping, composición y redondeo. Sin ello no puede existir vector dorado ni conformidad entre renderizadores.

### 5.5 Significado de bounds

Debe definirse si bounds son:

- una promesa validable de que no hay efecto fuera;
- solo una región de evaluación proporcionada por el autor;
- o una optimización conservadora derivada por el compilador.

Con campos arbitrarios, demostrar matemáticamente la primera opción es costoso. Para el perfil inicial, bounds debe ser la **región explícita de aplicación** intersectada con canvas/clip; nunca una afirmación inferida que el runtime deba probar.

### 5.6 Presupuesto de trabajo

`evaluaciones × nodos` es una buena cota inicial, pero falta contar:

- coste distinto por opcode;
- submuestras de antialiasing;
- segmentos adaptativos;
- invocaciones desde símbolos/patrones;
- transformaciones y composición;
- acceso repetido a nodos compartidos;
- overflow en aritmética de conteos.

El validador debe calcular una cota conservadora con enteros comprobados antes de asignar o renderizar. El renderer debe mantener además un contador dinámico como defensa secundaria.

## 6. Riesgos técnicos y mitigaciones

| Riesgo | Prob. | Impacto | Mitigación / gate |
|---|---:|---:|---|
| Explosión combinatoria del componedor | Alta | Alta | Búsqueda por niveles, límites deterministas por cantidad/iteraciones, no por reloj para reproducibilidad |
| Divergencia numérica entre plataformas | Alta | Alta | Perfil algebraico mínimo, evaluator de referencia, vectores dorados y redondeo normativo |
| Render por campo demasiado costoso | Alta | Alta | Bounds obligatorios, coste estático, tiles/culling semánticamente neutros y límites por work units |
| Funciones serialmente mayores que alternativas | Media | Media | Medir bytes reales tras cuantización; rechazo natural |
| Fitting bueno antes y malo después de cuantizar | Alta | Alta | Quantization-in-the-loop y segunda optimización limitada sobre representación cuantizada |
| Calidad no comparable con lossless | Alta | Alta | Separar perfiles exact/lossy y baselines equivalentes; nunca presentar MAE bajo como exactitud |
| Duplicación de primitivas existentes | Alta | Media | `Level 0` debe reutilizar candidatos existentes; función solo gana si aporta composición/reuso/coste |
| Superficie de ataque por DAG y referencias | Media | Alta | Sin ciclos/recursión, índices topológicos, límites pequeños, validación previa y fuzzing |
| Regresión de Exact Core | Baja si se aísla | Alta | Proyectos/namespaces experimentales y ninguna modificación binaria en fases 1–5 |
| Métricas dependientes de máquina | Media | Media | Separar work units deterministas de tiempo de pared; registrar ambos |
| Plan demasiado amplio para validar hipótesis | Alta | Alta | Vertical slice y gates de abandono antes de composición/serialización |

## 7. Evaluación fase por fase del plan original

| Fase original | Viabilidad | Dependencias reales | Ajuste recomendado |
|---|---|---|---|
| 1. Ajuste fuera del formato | **Alta** | Modelos internos, datasets de puntos, renderer de laboratorio | Empezar aquí; línea y cuadrática primero, seno solo exploratorio |
| 2. SDF internas | **Alta** | Convención de coordenadas y raster de referencia | Limitar a círculo/rect/segmento y booleanas duras |
| 3. IR funcional | **Alta** | Tipos y semántica derivados de fases 1–2 | Adelantar una IR mínima, no diseñar todavía el formato |
| 4. Componedor progresivo | **Media** | Regiones/contornos, coste, fitting, residual | Dividir en registro simple, composición binaria y residual; gate entre subfases |
| 5. Renderer experimental | **Media-alta** | Política de muestreo y AA cerrada | Proyecto separado dependiente solo de contratos experimentales |
| 6. Perfil serial | **Baja hoy** | Todos los bloqueadores de §5 y benchmarks positivos | No iniciar hasta gate formal de especificación |
| 7. Benchmarking | **Alta y debe empezar antes** | Corpus y métricas extendidas | Hacer transversal desde fase 0, no penúltima |
| 8. Decisión | **Alta** | Resultados reproducibles | Conservar; definir umbrales antes del experimento |

El orden original tiene una tensión: la Fase 3 crea la IR después de dos prototipos que ya necesitan expresar funciones, mientras benchmarking aparece demasiado tarde. La secuencia corregida debe crear una IR mínima temprano y medir desde el primer vertical slice.

## 8. Arquitectura recomendada sobre este repositorio

### 8.1 Fases preformato

Para evitar dependencias circulares y preservar Exact Core:

```text
src/SIC.Functional.Contracts/       # IR interna tipada, perfiles y resultados
src/SIC.Functional.Synthesis/       # extracción, familias, fitting, composición, coste
src/SIC.Functional.Rendering/       # evaluator/rasterizador experimental
tests/SIC.Functional.*.Tests/
```

`SIC.Functional.Synthesis` puede depender de `SIC.Rendering` para `SicImage` al principio, aunque a medio plazo conviene mover el raster canónico a un contrato neutral para evitar que “synthesis” dependa del renderer estable. `SIC.Compiler` debe integrar el experimento solo mediante un adaptador opt-in una vez que pueda emitir un programa completo verificable.

No se recomienda `Sic.Runtime.Functional` en fases tempranas: no hay bytes funcionales que ejecutar. El evaluator pertenece al laboratorio de rendering hasta existir un perfil serial.

### 8.2 Fase serial, si supera los gates

Solo entonces añadir:

```text
src/SIC.Functional.Format/
src/SIC.Functional.Validation/
src/SIC.Functional.Runtime/
```

La alternativa de modificar directamente `SIC.Format`, `SIC.Validation` y `SIC.Runtime` abarata el primer parche pero mezcla un perfil experimental con el contrato congelado y aumenta el riesgo de aceptar archivos ambiguos. Un perfil derivado merece fronteras explícitas y tests de que Exact Core continúa rechazando `FUNC` crítico.

### 8.3 Contratos mínimos sugeridos

```text
FunctionalExpression
  Kind, OutputType, Nodes(topological order), Parameters, EvaluationRegion

FunctionalNode
  Opcode, OutputType, InputIndices, Immediate

FunctionalSynthesisProfile
  AllowedFamilies, SearchLimits, NumericPolicy, QualityPolicy, CostPolicy

FunctionalCandidate
  Region, Expression, QuantizedExpression, Metrics, RejectionReasons

FunctionalCandidateMetrics
  EstimatedBytes, SerializedBytes?, ErrorVector, CompileWork,
  RenderWork, WallTime, NumericalRisk
```

La IR debe ser inmutable, usar índices topológicos hacia nodos anteriores y derivar profundidad/tipos; no debe confiar en valores de profundidad o complejidad suministrados.

## 9. Hoja de ruta corregida con gates

### Fase 0 — Saneamiento y protocolo

- eliminar la duplicación íntegra del documento fuente (las secciones 1–72 aparecen dos veces);
- corregir fórmulas Markdown dañadas y términos inconsistentes;
- escoger semántica de coordenadas, calidad y cuantización para el laboratorio;
- fijar corpus, baselines, seeds y umbrales antes de implementar;
- separar objetivos lossless y bounded-lossy.

**Gate 0:** especificación experimental mínima revisable y benchmark reproducible definido.

### Fase 1 — Vertical slice interno

- IR escalar/`Vec2` mínima: constante, `x`, `y`, `t`, parámetro, suma y multiplicación;
- familias línea y cuadrática;
- SDF de círculo como nodo cerrado;
- fitting acotado por iteraciones;
- rasterizador separado con cobertura binaria;
- cuantización de parámetros antes de la medición final;
- comparación contra polyline/polígono/primitiva Exact Core.

**Gate 1:** determinismo byte a byte en ejecuciones repetidas, rechazo estable y al menos un caso donde el candidato funcional domina a la alternativa SIC convencional sin exceder el presupuesto.

### Fase 2 — Análisis regional y coste

- máscara/contorno deterministas;
- candidatos regionales y compositor global;
- métricas de cobertura, borde, RGBA y alfa;
- frente de Pareto y perfiles de coste;
- contabilidad estática/dinámica de work units.

**Gate 2:** ninguna regresión Exact Core, presupuestos verificables y mejoras en varias escalas/tamaños, no solo ejemplos únicos.

### Fase 3 — Composición limitada

- SDF rectángulo/segmento;
- unión, intersección y diferencia binarias;
- canonicalización, hashing estructural y poda;
- profundidad máxima pequeña y sin smooth unions;
- análisis residual solo tras agotar familias simples.

**Gate 3:** crecimiento subexponencial bajo los límites definidos y valor medible sobre primitivas existentes.

### Fase 4 — Backend experimental robusto

- muestreo normativo de curvas;
- patrón fijo de antialiasing;
- clipping/transformación/alfa compatibles con SIC;
- fuzzing de DAGs y pruebas diferenciales scalar/SIMD si existe optimización;
- benchmarks .NET de evaluator y renderer por separado.

**Gate 4:** vectores dorados estables, cota de trabajo conservadora y throughput mínimo predefinido.

### Fase 5 — Diseño serial

- profile negotiation;
- layout versionado de `FUNC` y opcodes;
- parser/serializer separados;
- validación estructural y semántica;
- casos binarios válidos, truncados, desconocidos y maliciosos;
- prueba de rechazo por Exact Core.

**Gate 5:** especificación completa sin decisiones numéricas abiertas y revisión de seguridad.

### Fase 6 — Integración opt-in y decisión

- adaptador al compilador;
- selector con señales solo como preselección;
- comparación final usando artefactos emitidos;
- informe por clase y decisión de integrar, reducir, mantener experimental o abandonar.

## 10. Estrategia de pruebas necesaria

### 10.1 Unitarias

- tipado, aridad, orden topológico, profundidad y referencias;
- canonicalización idempotente y estable;
- evaluación de cada nodo en valores frontera;
- fitting con datasets exactos, ruidosos y degenerados;
- cuantización, overflow y no finitos;
- estimadores que nunca subestimen el trabajo real.

### 10.2 Propiedades y fuzzing

- todo DAG aceptado termina dentro del presupuesto;
- ningún DAG rechazado llega al evaluator;
- canonicalizar dos veces equivale a una vez;
- serializar/cargar conserva la IR canónica;
- evaluación nunca devuelve no finitos;
- bounds/clip impiden trabajo fuera de la región declarada;
- inputs arbitrarios no provocan stack overflow, OOM ni tiempos no acotados.

### 10.3 Integración y golden tests

- raster dorado por primitiva, composición y transformación;
- misma salida con ejecuciones repetidas y configuraciones de CPU distintas;
- candidato cuantizado renderizado contra fuente;
- mezcla regional conserva orden y source-over;
- Exact Core continúa cargando/renderizando sus vectores sin cambios;
- Exact Core rechaza `FUNC` crítico/perfil funcional no soportado.

### 10.4 Benchmark

El corpus mínimo A–J del plan debe ampliarse con:

- distintas resoluciones de cada caso;
- formas casi degeneradas y parámetros extremos;
- rasterizaciones provenientes de una semántica diferente a la del evaluator para evitar sobreajuste;
- controles negativos: fotografía, ruido, texto/UI y geometría ya óptima como primitiva;
- adversariales con alta profundidad, muchas referencias y regiones enormes;
- baselines de mejor SIC no funcional, PNG y WebP del mismo régimen de calidad.

Métricas obligatorias: bytes reales, vector de error, compilación (tiempo y work units), render (tiempo, work units y MPix/s), memoria, estabilidad de cuantización, candidatos explorados/podados y razón de descarte.

## 11. Criterios cuantitativos propuestos

Los valores definitivos deben calibrarse, pero deben fijarse antes del ensayo. Como punto de partida para un MVP:

- 100 % de ejecuciones repetidas producen el mismo RGBA8 y expresión canónica;
- 0 aceptaciones de `NaN`/infinito, ciclos, referencias futuras o presupuesto desbordado;
- la estimación de work units nunca es inferior al contador dinámico;
- el candidato funcional debe ahorrar al menos 10 % de bytes frente al mejor SIC convencional en el caso que pretende sustituir, o mejorar error con bytes y trabajo no mayores;
- al menos 3 familias positivas y 3 resoluciones por familia superan el umbral, para evitar una demostración anecdótica;
- fotografía y ruido son rechazados antes de búsqueda profunda;
- el coste de compilación tiene límite determinista por candidatos/iteraciones y un límite operativo externo de tiempo solo como watchdog;
- la suite Exact Core conserva 100 % de resultados.

No se propone aún un umbral universal de MPix/s: debe medirse primero el renderer .NET estable y compararse en el mismo entorno. Tampoco debe exigirse ganar siempre a WebP; sí debe reportarse con honestidad cuándo no lo hace.

## 12. Observaciones sobre el documento del plan

Antes de tratarlo como especificación implementable deben corregirse estos defectos editoriales y normativos:

1. **Duplicación completa:** el título y las secciones 1–72 reaparecen desde aproximadamente la mitad del archivo. Esto duplica el tamaño y permite divergencias futuras.
2. **Fórmulas dañadas:** varias expresiones usan corchetes de texto y fragmentos como `C*{\mathrm{render}}` o `\hat{R}*f`, lo que vuelve ambiguo el modelo de coste.
3. **Valores solo ilustrativos:** límites como 32 nodos, profundidad 8 o 4096 muestras no son normativos y carecen de justificación empírica.
4. **Decisiones abiertas críticas:** trigonometría, división, color fields, muestreo y antialiasing aparecen como opciones, no como semántica ejecutable.
5. **“Tiempo de compilación” y determinismo:** limitar búsqueda por tiempo puede cambiar resultados entre máquinas. Debe haber primero un límite determinista de trabajo y usar el reloj únicamente para cancelación operacional.
6. **Modo exacto ambiguo:** encontrar parámetros continuos que reproduzcan exactamente un raster depende de la rasterización de origen. El perfil debe definir “exacto” como igualdad del raster canónico emitido, no como igualdad de la forma matemática latente.
7. **Costo estimado vs real:** el plan debe exigir que la decisión final use bytes reales y mediciones del candidato cuantizado, como ya hace el compilador actual para Exact Core.

## 13. Decisión recomendada

### GO condicionado

Autorizar Fases 0–2 como investigación interna, opt-in y sin cambios binarios. La arquitectura actual hace este experimento razonablemente aislable y permite verificar candidatos con rigor.

### NO-GO actual

No autorizar todavía:

- chunk `FUNC` en archivos producidos por la CLI estable;
- nuevos opcodes en el perfil/version 0.1;
- evaluación funcional dentro de `SicRenderer` estable;
- selección lossy bajo la etiqueta de compilación exacta;
- trigonometría normativa;
- búsqueda composicional profunda o residual antes de validar el vertical slice.

### Condición para reconsiderar el perfil serial

Reabrir la decisión solo cuando los Gates 0–4 estén satisfechos, existan resultados reproducibles que mejoren el frente costo-calidad en más de una familia y resolución, y todas las decisiones de §5 estén cerradas en una especificación versionada.

## 14. Conclusión

El plan describe una extensión técnicamente posible y coherente con SIC, pero mezcla una buena tesis de investigación con detalles todavía demasiado abiertos para constituir una especificación de formato. El repositorio está mejor preparado para **evaluar** la idea de lo que está para **serializarla**: ya sabe producir, rechazar, medir y verificar candidatos completos, pero todavía no sabe segmentar, aproximar, componer regiones ni ejecutar un DAG matemático.

La implementación más rigurosa no consiste en trasladar las 72 secciones directamente a clases. Consiste en proteger Exact Core, reducir el problema a un vertical slice falsable, medir desde el inicio, incorporar cuantización y presupuestos en el bucle de diseño y permitir que los datos cancelen la iniciativa antes de crear deuda de formato. Bajo esas condiciones, el prototipo tiene viabilidad alta; el perfil serial completo conserva viabilidad incierta hasta resolver determinismo, rasterización, negociación, seguridad y ventaja empírica.

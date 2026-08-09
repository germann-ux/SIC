# Arquitectura unificada del SIC futuro

Los términos **DEBE**, **NO DEBE**, **DEBERÍA** y **PUEDE** son normativos. Esta arquitectura es objetivo de implementación; el software actual no la implementa todavía.

## 1. Modelo del sistema

```text
Imagen canónica RGBA8
  -> análisis estructural
       -> primitivas discretas | gradientes | patrones/símbolos
       -> expresiones funcionales | recursos raster | híbridos
  -> candidatos serializables SIC1
  -> parseo + validación normativa + ejecución normativa
  -> comparación exacta o bounded-lossy contra RGBA8
  -> frontera admisible y selección del artefacto óptimo
```

No existen “SIC clásico” y “SIC funcional” como productos. Una **representación** es una estrategia para construir partes de una escena común. Una **familia** declara recursos y aplicaciones que entiende; no posee su propio contenedor, raster final ni selector.

## 2. Componentes y fronteras

1. **Frontend canónico:** decodifica cualquier fuente a ancho, alto y bytes RGBA8 en orden de filas, canales no premultiplicados. Esta imagen es la única verdad para fidelidad.
2. **Análisis estructural:** calcula evidencia (regiones, bordes, gradientes, repetición) sin decidir formato ni alterar la imagen. Puede compartir evidencia inmutable entre generadores.
3. **Generadores de representación:** producen escenas candidatas completas usando Traditional, Functional, Raster o combinaciones. Cada salida debe satisfacer el modelo común y ser serializable.
4. **Modelo de escena/contratos:** canvas, tablas de recursos, expresiones, aplicaciones y política de fidelidad; no contiene lógica de parser, heurísticas ni objetos mutables del renderer.
5. **Formato:** convierte modelo↔bytes SIC1 de modo determinista; solo comprueba integridad estructural necesaria para materializar de forma segura.
6. **Validador:** resuelve referencias, tipos, semántica y presupuestos y produce un `ValidatedArtifact` inmutable. Un artefacto no validado NO DEBE llegar a ejecución.
7. **Ejecución normativa:** recorre una lista global de aplicaciones, evalúa recursos/DAG y rasteriza/comporta según la especificación. No repara datos ni infiere intención.
8. **Evaluador de candidato:** serializa, parsea, valida, ejecuta, compara contra la imagen canónica y registra bytes, error y costes reales/estáticos.
9. **Selector:** filtra inadmisibles y aplica el orden total normativo. No conoce clases concretas de generadores.

## 3. Dependencias permitidas

```text
Canonical + Contracts + NumericSemantics
       ^          ^
       |          +-- Format
       |          +-- Validation -- creates --> ValidatedArtifact
       |          +-- Execution/Rendering (only validated input)
       +-- Analysis <-- Candidate generators (Traditional/Functional/Hybrid/Raster)
                              |
Format + Validation + Execution + Fidelity --> CandidateEvaluation --> Selection
CLI/Benchmarking -----------------------------------------------------> orchestration
```

- Contracts y NumericSemantics NO DEBEN depender de Format, generadores, ejecución ni CLI.
- Format NO DEBE depender de análisis o selección.
- Validation NO DEBE ejecutar píxeles ni llamar generadores.
- Execution NO DEBE aceptar el grafo contractual crudo.
- Generadores NO DEBEN medir tamaños estimados como definitivos ni invocar caminos privados que eviten round-trip.
- Selection depende solo de evaluaciones normalizadas y política versionada.

Los proyectos actuales son ubicaciones previstas, no fronteras inmutables: `SIC.Contracts` absorberá el contrato común; `SIC.Format`, `SIC.Validation`, `SIC.Runtime` y `SIC.Rendering` se convertirán en las rutas únicas. `SIC.Functional.*` aportará código que se migra hacia esas rutas, sin crear `SIC.Functional.Format/Runtime` paralelos.

## 4. Modelo común de escena y candidato

Una `Scene` contiene:

- `Canvas(width:u32,height:u32,colorSpace=SRGB8_ALPHA8)`;
- tablas con IDs locales: `TraditionalResource`, `RasterResource`, `Expression`, `ParameterSet`;
- `Application[]` en orden alfa total;
- declaración de capacidades y presupuesto;
- declaración de fidelidad del artefacto.

Una `Application` es `(applicationId, bounds, clipRef?, geometrySource, paintSource, alphaSource, maskSource?, blend, transform)`. Cada fuente es una referencia tipada a un recurso tradicional, raster o expresión, o un literal permitido. Las fuentes se combinan en una aplicación; las aplicaciones se componen en el orden serial. Así se representa un híbrido sin convertir Functional en opcodes Exact Core.

- **ExactCore/Traditional:** primitivas discretas, gradientes y recursos/símbolos/patrones expresados como recursos/aplicaciones comunes.
- **Functional:** expresiones tipadas para geometría/cobertura, color o alfa y parámetros inmutables.
- **Raster:** texel RGBA8 o máscara acotada con muestreo especificado.
- **Hybrid:** no es un cuarto runtime; es una escena cuya lista usa más de una familia, incluso dentro de una misma aplicación mediante fuentes distintas.

Un `CandidateArtifact` DEBE contener bytes SIC1 inmutables, hash de esos bytes, identidad del generador, declaración `Exact|BoundedLossy(thresholds)`, costes y trazas de validación. Una propuesta lógica previa a serializar se denomina `CandidateDraft` y NO compite.

## 5. Recorrido obligatorio

1. Normalizar a RGBA8 y fijar hash de origen.
2. Analizar una vez; los generadores enumeran drafts bajo presupuesto.
3. Canonicalizar cada escena y serializarla. Fallo de serialización descarta el draft.
4. Medir `artifactBytes` por longitud exacta; deduplicar por hash.
5. Parsear los bytes recién producidos como entrada no confiable.
6. Validar estructura, referencias, tipos, semántica y presupuesto.
7. Ejecutar el `ValidatedArtifact` con runtime normativo.
8. Comparar todos los píxeles/canales con el origen y verificar la declaración.
9. Medir/registrar coste de validación y ejecución; filtrar límites operativos.
10. Seleccionar sobre candidatos admisibles mediante la política común.

Ningún resultado en memoria previo al round-trip puede saltar los pasos 3–8.

## 6. Extensión

Se reservan namespaces de `resourceKind`, `sourceKind`, `operationSet` y chunks. Una extensión crítica nueva requiere minor si lectores de la misma major pueden rechazarla limpiamente; cambios de significado, números, composición o layout requieren major. Toda operación nueva publica firma, dominio, semántica numérica, coste estático y vectores golden antes de asignar ID. Los chunks no críticos solo pueden ser metadatos sin efecto visual.

## 7. Límites de responsabilidad

- El análisis propone; nunca declara conformidad.
- La representación describe; no determina bytes por sí sola.
- El formato preserva estructura; no prueba tipado completo.
- La validación acepta/rechaza; no corrige ni rasteriza.
- La ejecución interpreta únicamente lo validado; no aplica heurísticas.
- La comparación determina fidelidad; no favorece familias.
- La selección optimiza únicamente entre candidatos admisibles.

## 8. Compatibilidad

`SIC0` continúa siendo legible por el código actual. El futuro puede ofrecer un importador explícito SIC0→modelo común, pero no es requisito de la primera implementación SIC1 y nunca será el camino interno obligatorio de Functional. Un escritor SIC1 no emite SIC0 salvo petición y demostración de representabilidad exacta.

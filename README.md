# SIC

Repositorio de trabajo para SIC (Sucesión Image Codec), un formato gráfico declarativo que reconstruye imágenes mediante una secuencia finita y acotada de instrucciones.

## Estado implementado

El pipeline operativo separa lectura binaria, materialización/normalización, validación y ejecución. Actualmente incluye:

- perfil de render mínimo: `CLEAR`, rectángulos, rectángulos redondeados, círculos, polígonos y gradiente lineal;
- estado gráfico, traslación, escala, clipping transformado y símbolos `SYMB`/`DRAW_SYMBOL`;
- colores RGBA8 directos o paleta `PLTE`, resueltos antes del runtime;
- composición alfa `source-over` y exportación PPM;
- parser defensivo con CRC32, chunks críticos, campos reservados, `END` estricto y límites de chunks/payloads/instrucciones;
- límites operativos de canvas, recursos, pila, llamadas a símbolos e instrucciones ejecutadas;
- serializer binario del perfil mínimo;
- compilador PNG → SIC exacto con candidatos de fondo/rectángulos 2D, gradiente y símbolos periódicos para PNG de 8 bits no entrelazados en gris, RGB o RGBA;
- selector explicable entre SIC, PNG y WebP;
- benchmark reproducible de tamaño, compilación y render, con baseline WebP opcional;
- CLI para generar muestras, renderizar, compilar, seleccionar y medir.

## CLI

```text
sic sample output.sic
sic render input.sic output.ppm
sic compile input.png output.sic
sic select input.png
sic benchmark input.png [baseline.webp]
```

## Estructura

- `Docs/V0.1/`: especificaciones normativas y documentos de diseño. La ISA canónica es `SIC_ISA_v0.1.md`.
- `src/SIC.Contracts/`: contrato público tipado.
- `src/SIC.Format/`: parser, CRC32 y serializer `.sic`.
- `src/SIC.Validation/`: validación semántica y de recursos.
- `src/SIC.Runtime/`: normalización y pipeline de ejecución.
- `src/SIC.Rendering/`: rasterización y composición.
- `src/SIC.Compiler/`: decoder/compilador PNG.
- `src/SIC.Selection/`: recomendación de formato.
- `src/SIC.Benchmarking/`: protocolo programático reproducible.
- `benchmarks/`: corpus determinista, harness de referencia y resultados completos versionados en JSON, CSV y Markdown.
- `tests/`: pruebas por capa e integración.

## Límites actuales

El compilador PNG prioriza exactitud verificable: cada candidato se renderiza y compara antes de competir por tamaño. `PATT`, ruido, gradiente radial, rotación y contornos pertenecen a extensiones posteriores al perfil mínimo. El benchmark acepta un WebP pre-codificado para evitar fijar implícitamente un encoder, versión o política de calidad no comparable.

Los resultados reproducibles más recientes están documentados en `benchmarks/results/2026-08-01_reference_report.md`; los datos sin redondear y hashes de cada artefacto están en el JSON contiguo.

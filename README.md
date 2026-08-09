# SIC

Repositorio de trabajo para SIC (Sucesión Image Codec), un formato gráfico declarativo que reconstruye imágenes mediante una secuencia finita y acotada de instrucciones.

El comportamiento implementado corresponde a la familia heredada **Exact Core/SIC0 v0.1**. Ya no está congelada como núcleo arquitectónico: [ADR-0003](Docs/Decisions/ADR-0003-unified-representation-architecture.md) reemplaza ADR-0001 y establece una arquitectura única para representaciones tradicionales, funcionales e híbridas. El contrato implementado no cambia durante esta fase documental.

La arquitectura futura, sus contratos normativos y el plan de migración se indexan en [`Docs/README.md`](Docs/README.md). `SIC.Functional.*` es evidencia/prototipo reutilizable, pero no constituye un segundo producto ni autoriza todavía cambios ejecutables.

Para generar evidencia local antes de reabrir cualquier gate funcional:

```text
powershell -ExecutionPolicy Bypass -File eng/run-functional-readiness.ps1
```

El script registra entorno, restore bloqueado, build y pruebas en Debug/Release, descubrimiento de tests y benchmark funcional nativo con baselines PNG/WebP verificados.

Para una ejecución de gate que falle si no están disponibles `cwebp` y `dwebp`:

```text
powershell -ExecutionPolicy Bypass -File eng/run-functional-readiness.ps1 -RequireWebp
```

El laboratorio funcional implementa gramática cerrada y tipada, trabajo estático de compilación/render, raster normativo de máscaras y curvas, fitting guiado por contorno/momentos, cuantización antes de medir, composición residual booleana y selección explicable mediante componentes `S/E/R/C/N`. Los campos de color, el corpus real licenciado y cualquier perfil serial continúan explícitamente fuera del gate; las estimaciones funcionales nunca se reportan como bytes serializados.

## Estado implementado

El pipeline operativo separa lectura binaria, materialización/normalización, validación y ejecución. Actualmente incluye:

- perfil de render mínimo: `CLEAR`, rectángulos, rectángulos redondeados, círculos, polígonos y gradiente lineal;
- estado gráfico, traslación, escala, clipping transformado y símbolos `SYMB`/`DRAW_SYMBOL`;
- colores RGBA8 directos o paleta `PLTE`, resueltos antes del runtime;
- composición alfa `source-over` y exportación PPM;
- parser defensivo con CRC32, chunks críticos, campos reservados, `END` estricto y límites de chunks/payloads/instrucciones;
- límites operativos de canvas, recursos, pila, llamadas a símbolos e instrucciones ejecutadas;
- serializer binario del perfil mínimo;
- compilador raster RGBA8 → SIC exacto por passes; PNG de 8 bits no entrelazado en gris, RGB o RGBA es el frontend actual;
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
- `src/SIC.Core.FSharp/`: núcleo semántico interno en F#, con DU tipada, reglas puras, mapeo de contratos y normalización.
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

Las conclusiones versionadas y el historial de decisiones están organizados en `benchmarks/reports/`. Las ejecuciones completas, datos sin redondear y artefactos regenerables se escriben en `benchmarks/results/` y no se versionan.

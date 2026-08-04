# Benchmarks SIC

Este directorio contiene los harnesses reproducibles, sus corpus y los informes que vale la pena conservar.

## Harness de referencia

```bash
python3 benchmarks/run_reference_benchmarks.py
```

Genera un corpus determinista RGBA8, lo codifica como PNG lossless, WebP lossless y SIC exacto multi-estrategia, verifica fidelidad y registra datos completos en JSON/CSV. El modelo SIC incluye fondo dominante, rectángulos fusionados, gradiente lineal y mosaicos compactos `DRAW_PATTERN`; cada candidato compite por bytes serializados reales.

Los tiempos del harness son de referencia Python y no sustituyen los tiempos del runner nativo `SIC.Benchmarking`. El informe distingue explícitamente ambos tipos de medición.

## Harness funcional de referencia

```bash
python3 benchmarks/run_functional_reference_benchmarks.py
```

Ejecuta un espejo semántico determinista del laboratorio `SIC.Functional.*` sobre el corpus A–J en 16², 32² y 64². Compara la estimación funcional contra bytes serializados SIC Exact, PNG y WebP lossless. No sustituye una ejecución .NET: el tamaño funcional sigue siendo estimado y los tiempos Python no representan el evaluator o rasterizador nativos.

## Organización

- `corpus/`: manifiestos e insumos estables necesarios para reproducir las pruebas.
- `results/`: salidas locales completas. Se ignoran en Git porque contienen JSON/CSV regenerables, imágenes, binarios, logs y TRX.
- `reports/`: conclusiones humanas versionadas, agrupadas por referencia, decisión o gate.

Un run de benchmark debe poder borrarse y regenerarse sin perder una decisión del proyecto. Cuando una ejecución cambie una decisión, se publica un informe Markdown compacto en `reports/`; los artefactos y datos crudos permanecen en `results/`.

Consulta `reports/README.md` para el índice histórico.

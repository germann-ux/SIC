# Benchmarks SIC

Este directorio contiene benchmarks reproducibles y resultados versionados.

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

## Resultados versionados

- `results/2026-08-01_reference_results.json`: fuente completa sin redondeos.
- `results/2026-08-01_reference_results.csv`: tabla interoperable.
- `results/2026-08-01_reference_report.md`: metodología, tablas y conclusiones.
- `results/2026-08-04_functional_reference_results.json`: resultados funcionales sin redondear y metadatos de ejecución.
- `results/2026-08-04_functional_reference_results.csv`: tabla funcional interoperable.
- `results/2026-08-04_functional_reference_report.md`: conclusiones del benchmark funcional.

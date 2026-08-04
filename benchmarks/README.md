# Benchmarks SIC

Este directorio contiene benchmarks reproducibles y resultados versionados.

## Harness de referencia

```bash
python3 benchmarks/run_reference_benchmarks.py
```

Genera un corpus determinista RGBA8, lo codifica como PNG lossless, WebP lossless y SIC exacto multi-estrategia, verifica fidelidad y registra datos completos en JSON/CSV. El modelo SIC incluye fondo dominante, rectángulos fusionados, gradiente lineal y mosaicos compactos `DRAW_PATTERN`; cada candidato compite por bytes serializados reales.

Los tiempos del harness son de referencia Python y no sustituyen los tiempos del runner nativo `SIC.Benchmarking`. El informe distingue explícitamente ambos tipos de medición.

## Resultados versionados

La ejecución más reciente es la del **2026-08-04**:

- `results/2026-08-04_reference_results.json`: fuente completa sin redondeos.
- `results/2026-08-04_reference_results.csv`: tabla interoperable.
- `results/2026-08-04_reference_report.md`: metodología, tablas y conclusiones.

Las tandas anteriores se conservan en el mismo directorio para permitir comparaciones
históricas sin sobrescribir la evidencia original.

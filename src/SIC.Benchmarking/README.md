# SIC.Benchmarking

Benchmark reproducible del pipeline PNG → SIC → raster.

`SicBenchmarkRunner` recibe los mismos bytes PNG y, opcionalmente, una codificación WebP equivalente. Reporta tamaños de PNG/WebP/SIC, distribuciones de compilación/renderizado, fidelidad y número de instrucciones. La CLI expone el flujo mediante:

El resultado nativo incluye distribuciones de tiempo (mínimo, mediana, media, p95, máximo y desviación), bytes asignados, throughput, ratios de tamaño, bits por píxel, fidelidad RGBA exacta y hashes SHA-256. Ejecuta calentamientos antes de tomar muestras.

```text
sic benchmark input.png [baseline.webp]
```

Para una comparación justa, PNG y WebP deben representar el mismo asset, dimensiones y política de fidelidad. Los resultados se emiten como JSON para poder versionarlos y compararlos sin depender de una UI.

El corpus reproducible y los resultados de referencia versionados se encuentran en `benchmarks/`. Los tiempos Python de referencia no deben mezclarse con los del runner .NET.

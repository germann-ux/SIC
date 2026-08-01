# SIC.Benchmarking

Benchmark reproducible del pipeline PNG → SIC → raster.

`SicBenchmarkRunner` recibe los mismos bytes PNG y, opcionalmente, una codificación WebP equivalente. Reporta tamaños de PNG/WebP/SIC, tiempo de compilación, media de renderizado y número de instrucciones. La CLI expone el flujo mediante:

```text
sic benchmark input.png [baseline.webp]
```

Para una comparación justa, PNG y WebP deben representar el mismo asset, dimensiones y política de fidelidad. Los resultados se emiten como JSON para poder versionarlos y compararlos sin depender de una UI.

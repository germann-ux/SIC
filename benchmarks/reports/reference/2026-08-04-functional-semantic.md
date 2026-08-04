# SIC Functional — benchmark de referencia semántica

**Fecha:** 2026-08-04  
**Commit:** `6146c83622cf81565d1c26de0f4fa0cff18c937a`  
**Ejecución:** espejo semántico Python; no es rendimiento .NET ni serialización funcional.

## Resultados

| Resolución | Caso | Resultado | Familia | Est. funcional | SIC exact | PNG | WebP | Ahorro vs mejor |
|---:|:---:|---|---|---:|---:|---:|---:|---:|
| 16² | A | exacto | line-implicit-v1 | 96 | 76 | 93 | 46 | -108.7% |
| 16² | B | rechazado: no-exact-family | — | — | 124 | 104 | 56 | — |
| 16² | C | exacto | circle-sdf-v1 | 126 | 172 | 110 | 62 | -103.2% |
| 16² | D | rechazado: no-exact-family | — | — | 388 | 137 | 66 | — |
| 16² | E | exacto | line-implicit-v1 | 96 | 76 | 97 | 52 | -84.6% |
| 16² | F | rechazado: no-exact-family | — | — | 412 | 88 | 62 | — |
| 16² | G | rechazado: composition-depth | — | — | 3124 | 90 | 52 | — |
| 16² | H | rechazado: composition-depth | — | — | 1492 | 193 | 90 | — |
| 16² | I | rechazado: composition-depth | — | — | 1732 | 207 | 90 | — |
| 16² | J | rechazado: composition-depth | — | — | 1516 | 206 | 92 | — |
| 32² | A | exacto | line-implicit-v1 | 96 | 76 | 117 | 48 | -100.0% |
| 32² | B | rechazado: no-exact-family | — | — | 268 | 145 | 76 | — |
| 32² | C | exacto | circle-sdf-v1 | 126 | 268 | 145 | 74 | -70.3% |
| 32² | D | rechazado: no-exact-family | — | — | 628 | 192 | 102 | — |
| 32² | E | exacto | line-implicit-v1 | 96 | 76 | 119 | 52 | -84.6% |
| 32² | F | rechazado: no-exact-family | — | — | 796 | 117 | 60 | — |
| 32² | G | rechazado: composition-depth | — | — | 12340 | 115 | 54 | — |
| 32² | H | rechazado: composition-depth | — | — | 5476 | 467 | 188 | — |
| 32² | I | rechazado: composition-depth | — | — | 6124 | 457 | 190 | — |
| 32² | J | rechazado: composition-depth | — | — | 5596 | 457 | 188 | — |
| 64² | A | exacto | line-implicit-v1 | 96 | 76 | 172 | 48 | -100.0% |
| 64² | B | rechazado: no-exact-family | — | — | 508 | 218 | 110 | — |
| 64² | C | exacto | circle-sdf-v1 | 126 | 508 | 236 | 114 | -10.5% |
| 64² | D | rechazado: no-exact-family | — | — | 1108 | 334 | 154 | — |
| 64² | E | exacto | line-implicit-v1 | 96 | 76 | 153 | 52 | -84.6% |
| 64² | F | rechazado: no-exact-family | — | — | 1564 | 168 | 58 | — |
| 64² | G | rechazado: composition-depth | — | — | 49204 | 174 | 56 | — |
| 64² | H | rechazado: composition-depth | — | — | 22564 | 1372 | 574 | — |
| 64² | I | rechazado: composition-depth | — | — | 22228 | 1397 | 576 | — |
| 64² | J | rechazado: composition-depth | — | — | 22972 | 1383 | 576 | — |

## Resumen

- Candidatos exactos aceptados: **9/30**.
- Casos aceptados en las tres resoluciones: **A (línea), C (círculo) y E (rectángulo/contorno cerrado)**.
- B (cuadrática) y D (perforada) no alcanzan el oráculo exacto con las familias generadas actualmente.
- F se rechaza por color funcional no soportado; G–J se detienen por profundidad de composición.
- Ningún candidato aceptado mejora el menor de SIC Exact, PNG y WebP lossless. El mejor resultado relativo es C a 64², pero todavía es **10,5 % mayor** que WebP.

## Interpretación

El resultado no supera Gate 3. Las familias simples sí son deterministas y exactas en sus casos positivos, pero el overhead estimado domina en imágenes pequeñas y WebP gana los nueve casos aceptados. La familia cuadrática actual infiere parámetros únicamente desde el bounding box y no reproduce el corpus B.

El resultado E se atribuye a `line-implicit-v1` porque el campo de semiplano se evalúa exclusivamente dentro del bounding box regional y, en ese dominio, cubre el rectángulo completo. No demuestra ajuste de una recta oblicua. La forma perforada D tampoco llega al compositor booleano: el motor actual no enumera automáticamente diferencia de dos candidatos dentro de una misma región.

Los baselines son bytes realmente serializados: SIC Exact usa el candidato de rectángulos fusionados, PNG usa filtros adaptativos y zlib nivel 9, y WebP usa `WebPEncodeLosslessRGBA`; WebP se decodifica y compara byte a byte. El tamaño funcional continúa siendo una estimación.

Los tiempos `reference_elapsed_ns` del JSON sirven para diagnosticar este harness Python. No deben publicarse como throughput del evaluator o rasterizador .NET.

## Reproducibilidad

```bash
python3 benchmarks/run_functional_reference_benchmarks.py
```

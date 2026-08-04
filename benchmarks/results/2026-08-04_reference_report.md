# SIC v0.1 — Benchmark reproducible del perfil mínimo

**Fecha:** 2026-08-04

**Tipo de ejecución:** harness de referencia reproducible

**Corpus:** 9 imágenes sintéticas deterministas de 256×256 RGBA8

**Comparadores:** PNG lossless, WebP lossless y SIC exacto multi-estrategia

## 1. Objetivo y alcance

Este informe mide el compilador exacto multi-estrategia de referencia: fondo dominante, rectángulos fusionados, gradiente lineal y mosaicos mediante `DRAW_PATTERN`. Se registran estructura de entrada, tamaño, bits por píxel, ratios, ahorro, número de instrucciones, distribuciones temporales, memoria trazada, throughput, fidelidad y hashes SHA-256.

Los tamaños SIC son byte-equivalentes al contenedor v0.1 emitido por las estrategias documentadas, incluidos los chunks de recursos `SYMB`/`PATT` y la instrucción `DRAW_PATTERN`. Los tiempos marcados como **reference** corresponden al harness Python y sirven para reproducibilidad/tendencias algorítmicas; **no deben presentarse como rendimiento del runtime .NET**.

## 2. Entorno y protocolo

- Plataforma: `Linux-6.12.13-x86_64-with-glibc2.39`.
- Python: `3.14.4`; CPUs lógicas: `3`.
- PNG: zlib nivel 9 y selección adaptativa por fila entre filtros 0–4.
- WebP: `WebPEncodeLosslessRGBA` de `libwebp.so` 1.3.2; cada salida fue decodificada y comparada byte a byte.
- SIC: compilación, serialización, parsing y render exactos de referencia.
- Calentamientos: 2; repeticiones de encode/compile: 7; repeticiones de render: 15.
- Cronómetro: `time.perf_counter_ns`; memoria: pico de `tracemalloc` durante la serie.
- Todos los casos, seeds y generación de píxeles están incluidos en `benchmarks/run_reference_benchmarks.py`.

## 3. Caracterización estructural completa

| Caso | Clase | Colores | Entropía bpp | Repetición H | Variación | Score | Estrategia | Sin WebP | Con WebP | Instr. |
|---|---|---|---|---|---|---|---|---|---|---|
| a_solid | A | 1 | -0.000 | 1.000 | 0.000 | 1.000 | merged-rectangles | SIC | WebP | 2 |
| a_ui_card | A | 5 | 1.758 | 0.993 | 0.012 | 0.990 | merged-rectangles | SIC | WebP | 12 |
| b_vertical_stripes | B | 2 | 1.000 | 0.941 | 0.029 | 0.957 | tiled-pattern | SIC | WebP | 3 |
| c_checkerboard_8px | C | 2 | 1.000 | 0.878 | 0.122 | 0.890 | tiled-pattern | SIC | WebP | 3 |
| c_pixel_art_tiles | C | 6 | 2.289 | 0.929 | 0.071 | 0.934 | tiled-pattern | PNG | WebP | 3 |
| d_linear_gradient | D | 256 | 8.000 | 0.000 | 0.500 | 0.175 | linear-gradient | SIC | WebP | 3 |
| f_radial_illustration | F | 255 | 7.682 | 0.207 | 0.793 | 0.186 | merged-rectangles | PNG | WebP | 38255 |
| g_photo_like | G | 60915 | 15.842 | 0.003 | 0.996 | 0.003 | merged-rectangles | PNG | WebP | 65058 |
| g_noise | G | 65413 | 15.996 | 0.000 | 1.000 | 0.000 | merged-rectangles | PNG | WebP | 65535 |

## 4. Tamaños, densidad y comparativas

Un ratio menor que 1 favorece a SIC. Un ahorro negativo significa que SIC ocupa más que el baseline.

| Caso | PNG B | WebP B | SIC B | PNG bpp | WebP bpp | SIC bpp | SIC/PNG | SIC/WebP | Δ SIC vs PNG | Δ SIC vs WebP |
|---|---|---|---|---|---|---|---|---|---|---|
| a_solid | 665 | 44 | 52 | 0.081 | 0.005 | 0.006 | 0.078 | 1.182 | 92.2% | -18.2% |
| a_ui_card | 764 | 116 | 292 | 0.093 | 0.014 | 0.036 | 0.382 | 2.517 | 61.8% | -151.7% |
| b_vertical_stripes | 689 | 52 | 156 | 0.084 | 0.006 | 0.019 | 0.226 | 3.000 | 77.4% | -200.0% |
| c_checkerboard_8px | 875 | 66 | 204 | 0.107 | 0.008 | 0.025 | 0.233 | 3.091 | 76.7% | -209.1% |
| c_pixel_art_tiles | 1219 | 200 | 2628 | 0.149 | 0.024 | 0.321 | 2.156 | 13.140 | -115.6% | -1214.0% |
| d_linear_gradient | 666 | 70 | 96 | 0.081 | 0.009 | 0.012 | 0.144 | 1.371 | 85.6% | -37.1% |
| f_radial_illustration | 14102 | 11088 | 918124 | 1.721 | 1.354 | 112.076 | 65.106 | 82.803 | -6410.6% | -8180.3% |
| g_photo_like | 120978 | 97076 | 1561396 | 14.768 | 11.850 | 190.600 | 12.906 | 16.084 | -1190.6% | -1508.4% |
| g_noise | 230370 | 196688 | 1572844 | 28.121 | 24.010 | 191.998 | 6.827 | 7.997 | -582.7% | -699.7% |

**Resultado de tamaño:** el compilador optimizado gana 5/9 casos frente a PNG y 0/9 frente a WebP lossless. La decisión se calcula siempre con los bytes realmente emitidos; las métricas estructurales no sustituyen esta comparación.

### 4.1 Mejora contra el compilador por runs original

| Caso | SIC anterior B | SIC optimizado B | Reducción | Estrategia |
|---|---|---|---|---|
| a_solid | 6196 | 52 | 99.16% | merged-rectangles |
| a_ui_card | 17332 | 292 | 98.32% | merged-rectangles |
| b_vertical_stripes | 98356 | 156 | 99.84% | tiled-pattern |
| c_checkerboard_8px | 196660 | 204 | 99.90% | tiled-pattern |
| c_pixel_art_tiles | 73780 | 2628 | 96.44% | tiled-pattern |
| d_linear_gradient | 1572916 | 96 | 99.99% | linear-gradient |
| f_radial_illustration | 1249012 | 918124 | 26.49% | merged-rectangles |
| g_photo_like | 1568188 | 1561396 | 0.43% | merged-rectangles |
| g_noise | 1572916 | 1572844 | 0.00% | merged-rectangles |


## 5. Distribuciones temporales del harness de referencia

### 5.1 Compilación SIC

| Caso | n | mín ms | mediana ms | media ms | p95 ms | máx ms | σ ms |
|---|---|---|---|---|---|---|---|
| a_solid | 7 | 457.382 | 499.018 | 516.741 | 693.993 | 693.993 | 74.392 |
| a_ui_card | 7 | 854.458 | 886.237 | 913.220 | 1040.130 | 1040.130 | 57.978 |
| b_vertical_stripes | 7 | 440.603 | 462.627 | 460.307 | 483.820 | 483.820 | 12.835 |
| c_checkerboard_8px | 7 | 493.602 | 573.615 | 571.641 | 636.313 | 636.313 | 45.484 |
| c_pixel_art_tiles | 7 | 533.183 | 622.981 | 623.818 | 715.423 | 715.423 | 56.364 |
| d_linear_gradient | 7 | 521.827 | 606.726 | 601.818 | 656.344 | 656.344 | 43.804 |
| f_radial_illustration | 7 | 1143.070 | 1291.364 | 1294.268 | 1627.978 | 1627.978 | 151.463 |
| g_photo_like | 7 | 1355.885 | 1373.347 | 1407.156 | 1559.429 | 1559.429 | 66.792 |
| g_noise | 7 | 1260.965 | 1321.529 | 1331.404 | 1445.640 | 1445.640 | 57.685 |

### 5.2 Parseo y render SIC

| Caso | n | mín ms | mediana ms | media ms | p95 ms | máx ms | σ ms |
|---|---|---|---|---|---|---|---|
| a_solid | 15 | 0.169 | 0.201 | 0.228 | 0.313 | 0.369 | 0.060 |
| a_ui_card | 15 | 1.197 | 1.448 | 1.512 | 2.061 | 2.287 | 0.307 |
| b_vertical_stripes | 15 | 75.408 | 102.635 | 101.640 | 107.183 | 114.491 | 7.878 |
| c_checkerboard_8px | 15 | 35.919 | 43.903 | 44.830 | 55.202 | 58.392 | 5.500 |
| c_pixel_art_tiles | 15 | 19.052 | 21.562 | 21.662 | 23.900 | 25.609 | 1.541 |
| d_linear_gradient | 15 | 844.888 | 1309.724 | 1280.199 | 1396.930 | 1409.156 | 132.476 |
| f_radial_illustration | 15 | 375.192 | 467.042 | 456.156 | 487.708 | 497.784 | 33.955 |
| g_photo_like | 15 | 589.992 | 761.692 | 728.977 | 814.817 | 921.800 | 90.351 |
| g_noise | 15 | 568.119 | 714.542 | 695.098 | 747.416 | 770.727 | 54.059 |

### 5.3 Encoders de referencia

| Caso | PNG med ms | PNG p95 ms | WebP med ms | WebP p95 ms |
|---|---|---|---|---|
| a_solid | 1438.620 | 1922.066 | 1.161 | 2.211 |
| a_ui_card | 1081.477 | 1139.511 | 2.760 | 3.575 |
| b_vertical_stripes | 1260.183 | 1677.429 | 15.174 | 15.423 |
| c_checkerboard_8px | 1089.008 | 1882.652 | 5.696 | 8.647 |
| c_pixel_art_tiles | 1115.749 | 1303.590 | 3.454 | 4.579 |
| d_linear_gradient | 1188.149 | 1536.046 | 10.668 | 10.878 |
| f_radial_illustration | 1113.172 | 1804.870 | 35.321 | 36.973 |
| g_photo_like | 1194.341 | 1378.459 | 218.510 | 249.298 |
| g_noise | 1227.175 | 1404.834 | 39.553 | 57.927 |

## 6. Memoria, throughput y fidelidad

| Caso | Pico compile B | Pico parse/render B | Compile MPix/s | Parse/render MPix/s | SIC exacto | WebP exacto | Píxeles distintos | MAE canal | Error máx |
|---|---|---|---|---|---|---|---|---|---|
| a_solid | 2988518 | 4726873 | 0.127 | 286.882 | True | True | 0 | 0 | 0 |
| a_ui_card | 2991477 | 4727889 | 0.072 | 43.355 | True | True | 0 | 0 | 0 |
| b_vertical_stripes | 2991573 | 4732072 | 0.142 | 0.645 | True | True | 0 | 0 | 0 |
| c_checkerboard_8px | 3100143 | 4732720 | 0.115 | 1.462 | True | True | 0 | 0 | 0 |
| c_pixel_art_tiles | 3062023 | 4769080 | 0.105 | 3.025 | True | True | 0 | 0 | 0 |
| d_linear_gradient | 3059487 | 4726789 | 0.109 | 0.051 | True | True | 0 | 0 | 0 |
| f_radial_illustration | 20580026 | 5645073 | 0.051 | 0.144 | True | True | 0 | 0 | 0 |
| g_photo_like | 35600919 | 6288377 | 0.047 | 0.090 | True | True | 0 | 0 | 0 |
| g_noise | 35804718 | 6299825 | 0.049 | 0.094 | True | True | 0 | 0 | 0 |

Todos los casos SIC y WebP fueron exactos: 0 píxeles distintos, MAE 0 y error máximo 0. El render SIC de referencia vuelve a parsear y verificar el contenedor/CRC en cada repetición. Los hashes completos de RGBA, PNG, WebP y SIC, además de todas las cifras sin redondear, están en el JSON adjunto.

## 7. Lectura por clase

- **Clase A (solid/UI):** la selección de fondo y fusión vertical reducen sólido de 6,196 a 52 bytes y UI de 17,332 a 292 bytes; ambos vencen a PNG.
- **Clase B/C:** franjas y checkerboard usan `DRAW_PATTERN` respaldado por `PATT`, bajan respectivamente a 156 y 204 bytes y vencen a PNG. Pixel art también elimina las instancias repetidas, aunque el coste de su tile todavía supera PNG/WebP.
- **Clase D (gradiente):** la detección exacta de `FILL_LINEAR_GRADIENT` reduce 1,572,916 bytes/65,538 instrucciones a 96 bytes/3 instrucciones y vence a PNG.
- **Clase F/G:** la fusión 2D reduce parcialmente la ilustración; fotografía y ruido siguen siendo rechazos naturales para SIC.
- **WebP lossless:** domina este corpus sintético; su mejor resultado es 44 bytes en sólido y el peor 196,688 bytes en ruido.

## 8. Implicaciones de ingeniería verificables

1. Las cuatro debilidades prioritarias quedaron convertidas en candidatos verificables: fondo dominante, fusión 2D, gradiente exacto y símbolo periódico.
2. La selección final compara bytes serializados de candidatos que fueron renderizados y verificados exactamente.
3. El selector debe conservar la medición de baselines reales: las features solas sirven para preselección, no para decidir almacenamiento.
4. `DRAW_PATTERN` elimina el overhead por instancia en checkerboard y pixel art; la siguiente optimización debe reducir el coste de la definición del tile y descubrir componentes repetidos no periódicos.
5. Mantener el rechazo de fotografía/ruido y medir siempre por clase.
6. Ejecutar el runner .NET en CI o en una máquina con SDK para separar coste del algoritmo, parser, validación y renderer nativos.

## 9. Archivos y reproducibilidad

- `benchmarks/run_reference_benchmarks.py`: corpus y harness completo.
- `benchmarks/generate_report.py`: generación determinista de este informe desde JSON.
- `benchmarks/results/2026-08-04_reference_results.json`: datos completos, hashes y métricas sin redondeo.
- `benchmarks/results/2026-08-04_reference_results.csv`: tabla plana para análisis.

```bash
python3 benchmarks/run_reference_benchmarks.py
python3 benchmarks/generate_report.py
```

Requiere Python 3 y `libwebp.so`; no requiere Pillow ni herramientas externas de PNG.

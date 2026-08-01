# SIC v0.1 — Benchmark reproducible del perfil mínimo

**Fecha:** 2026-08-01

**Tipo de ejecución:** harness de referencia reproducible

**Corpus:** 9 imágenes sintéticas deterministas de 256×256 RGBA8

**Comparadores:** PNG lossless, WebP lossless y SIC exacto multi-estrategia

## 1. Objetivo y alcance

Este informe mide el compilador exacto multi-estrategia de referencia: fondo dominante, rectángulos fusionados, gradiente lineal y mosaicos mediante `DRAW_PATTERN`. Se registran estructura de entrada, tamaño, bits por píxel, ratios, ahorro, número de instrucciones, distribuciones temporales, memoria trazada, throughput, fidelidad y hashes SHA-256.

Los tamaños SIC son byte-equivalentes al contenedor v0.1 emitido por las estrategias documentadas, incluidos los chunks `SYMB` y la instrucción `DRAW_PATTERN`. Los tiempos marcados como **reference** corresponden al harness Python y sirven para reproducibilidad/tendencias algorítmicas; **no deben presentarse como rendimiento del runtime .NET**.

## 2. Entorno y protocolo

- Plataforma: `Linux-6.18.35-x86_64-with-glibc2.39`.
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
| b_vertical_stripes | 689 | 52 | 164 | 0.084 | 0.006 | 0.020 | 0.238 | 3.154 | 76.2% | -215.4% |
| c_checkerboard_8px | 875 | 66 | 212 | 0.107 | 0.008 | 0.026 | 0.242 | 3.212 | 75.8% | -221.2% |
| c_pixel_art_tiles | 1219 | 200 | 2636 | 0.149 | 0.024 | 0.322 | 2.162 | 13.180 | -116.2% | -1218.0% |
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
| b_vertical_stripes | 98356 | 164 | 99.83% | tiled-pattern |
| c_checkerboard_8px | 196660 | 212 | 99.89% | tiled-pattern |
| c_pixel_art_tiles | 73780 | 2636 | 96.43% | tiled-pattern |
| d_linear_gradient | 1572916 | 96 | 99.99% | linear-gradient |
| f_radial_illustration | 1249012 | 918124 | 26.49% | merged-rectangles |
| g_photo_like | 1568188 | 1561396 | 0.43% | merged-rectangles |
| g_noise | 1572916 | 1572844 | 0.00% | merged-rectangles |


## 5. Distribuciones temporales del harness de referencia

### 5.1 Compilación SIC

| Caso | n | mín ms | mediana ms | media ms | p95 ms | máx ms | σ ms |
|---|---|---|---|---|---|---|---|
| a_solid | 7 | 329.269 | 341.150 | 347.383 | 373.551 | 373.551 | 16.223 |
| a_ui_card | 7 | 625.429 | 703.239 | 691.128 | 762.559 | 762.559 | 50.042 |
| b_vertical_stripes | 7 | 327.106 | 351.718 | 350.029 | 370.718 | 370.718 | 13.804 |
| c_checkerboard_8px | 7 | 368.502 | 416.309 | 418.109 | 479.047 | 479.047 | 35.123 |
| c_pixel_art_tiles | 7 | 456.877 | 480.613 | 499.009 | 546.609 | 546.609 | 34.282 |
| d_linear_gradient | 7 | 428.621 | 475.438 | 487.077 | 554.506 | 554.506 | 41.356 |
| f_radial_illustration | 7 | 806.686 | 830.942 | 856.865 | 927.963 | 927.963 | 47.252 |
| g_photo_like | 7 | 964.882 | 1054.245 | 1046.291 | 1130.147 | 1130.147 | 64.016 |
| g_noise | 7 | 967.662 | 979.295 | 1001.396 | 1068.595 | 1068.595 | 34.573 |

### 5.2 Parseo y render SIC

| Caso | n | mín ms | mediana ms | media ms | p95 ms | máx ms | σ ms |
|---|---|---|---|---|---|---|---|
| a_solid | 15 | 0.087 | 0.092 | 0.097 | 0.108 | 0.144 | 0.014 |
| a_ui_card | 15 | 0.917 | 0.959 | 1.020 | 1.219 | 1.284 | 0.119 |
| b_vertical_stripes | 15 | 84.407 | 87.656 | 88.266 | 93.251 | 95.863 | 3.218 |
| c_checkerboard_8px | 15 | 32.954 | 34.683 | 35.931 | 40.363 | 46.126 | 3.444 |
| c_pixel_art_tiles | 15 | 15.620 | 15.830 | 18.347 | 31.393 | 31.522 | 5.267 |
| d_linear_gradient | 15 | 742.820 | 1136.560 | 1105.885 | 1175.031 | 1188.135 | 109.452 |
| f_radial_illustration | 15 | 308.503 | 390.987 | 373.507 | 406.970 | 408.188 | 32.561 |
| g_photo_like | 15 | 463.752 | 580.868 | 570.736 | 604.159 | 623.817 | 35.118 |
| g_noise | 15 | 464.709 | 576.838 | 570.767 | 602.940 | 609.217 | 34.692 |

### 5.3 Encoders de referencia

| Caso | PNG med ms | PNG p95 ms | WebP med ms | WebP p95 ms |
|---|---|---|---|---|
| a_solid | 1077.183 | 1230.239 | 0.891 | 0.906 |
| a_ui_card | 827.655 | 1023.236 | 1.947 | 2.022 |
| b_vertical_stripes | 927.112 | 1464.840 | 14.791 | 16.771 |
| c_checkerboard_8px | 1033.527 | 1204.967 | 5.631 | 5.876 |
| c_pixel_art_tiles | 948.635 | 1092.191 | 2.808 | 2.878 |
| d_linear_gradient | 912.601 | 1443.481 | 8.652 | 8.736 |
| f_radial_illustration | 1001.114 | 1471.175 | 34.779 | 44.023 |
| g_photo_like | 998.322 | 1093.890 | 173.366 | 202.397 |
| g_noise | 1130.052 | 1224.754 | 33.786 | 35.329 |

## 6. Memoria, throughput y fidelidad

| Caso | Pico compile B | Pico parse/render B | Compile MPix/s | Parse/render MPix/s | SIC exacto | WebP exacto | Píxeles distintos | MAE canal | Error máx |
|---|---|---|---|---|---|---|---|---|---|
| a_solid | 2988518 | 4726873 | 0.189 | 678.335 | True | True | 0 | 0 | 0 |
| a_ui_card | 2991605 | 4727889 | 0.095 | 64.272 | True | True | 0 | 0 | 0 |
| b_vertical_stripes | 2991581 | 4733904 | 0.187 | 0.742 | True | True | 0 | 0 | 0 |
| c_checkerboard_8px | 3100151 | 4733392 | 0.157 | 1.824 | True | True | 0 | 0 | 0 |
| c_pixel_art_tiles | 3062031 | 4769752 | 0.131 | 3.572 | True | True | 0 | 0 | 0 |
| d_linear_gradient | 3059455 | 4726789 | 0.135 | 0.059 | True | True | 0 | 0 | 0 |
| f_radial_illustration | 20580026 | 5645073 | 0.076 | 0.175 | True | True | 0 | 0 | 0 |
| g_photo_like | 35600983 | 6288377 | 0.063 | 0.115 | True | True | 0 | 0 | 0 |
| g_noise | 35804782 | 6299825 | 0.065 | 0.115 | True | True | 0 | 0 | 0 |

Todos los casos SIC y WebP fueron exactos: 0 píxeles distintos, MAE 0 y error máximo 0. El render SIC de referencia vuelve a parsear y verificar el contenedor/CRC en cada repetición. Los hashes completos de RGBA, PNG, WebP y SIC, además de todas las cifras sin redondear, están en el JSON adjunto.

## 7. Lectura por clase

- **Clase A (solid/UI):** la selección de fondo y fusión vertical reducen sólido de 6,196 a 52 bytes y UI de 17,332 a 292 bytes; ambos vencen a PNG.
- **Clase B/C:** franjas y checkerboard usan `DRAW_PATTERN`, bajan respectivamente a 164 y 212 bytes y vencen a PNG. Pixel art también elimina las instancias repetidas, aunque el coste de su tile todavía supera PNG/WebP.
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
- `benchmarks/results/2026-08-01_reference_results.json`: datos completos, hashes y métricas sin redondeo.
- `benchmarks/results/2026-08-01_reference_results.csv`: tabla plana para análisis.

```bash
python3 benchmarks/run_reference_benchmarks.py
python3 benchmarks/generate_report.py
```

Requiere Python 3 y `libwebp.so`; no requiere Pillow ni herramientas externas de PNG.

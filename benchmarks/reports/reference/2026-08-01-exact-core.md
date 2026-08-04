# SIC v0.1 — Benchmark reproducible del perfil mínimo

**Fecha:** 2026-08-01

**Tipo de ejecución:** harness de referencia reproducible

**Corpus:** 9 imágenes sintéticas deterministas de 256×256 RGBA8

**Comparadores:** PNG lossless, WebP lossless y SIC exacto multi-estrategia

## 1. Objetivo y alcance

Este informe mide el compilador exacto multi-estrategia de referencia: fondo dominante, rectángulos fusionados, gradiente lineal y mosaicos mediante `DRAW_PATTERN`. Se registran estructura de entrada, tamaño, bits por píxel, ratios, ahorro, número de instrucciones, distribuciones temporales, memoria trazada, throughput, fidelidad y hashes SHA-256.

Los tamaños SIC son byte-equivalentes al contenedor v0.1 emitido por las estrategias documentadas, incluidos los chunks de recursos `SYMB`/`PATT` y la instrucción `DRAW_PATTERN`. Los tiempos marcados como **reference** corresponden al harness Python y sirven para reproducibilidad/tendencias algorítmicas; **no deben presentarse como rendimiento del runtime .NET**.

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
| a_solid | 7 | 327.664 | 334.410 | 339.337 | 381.105 | 381.105 | 17.455 |
| a_ui_card | 7 | 616.347 | 687.663 | 691.394 | 750.672 | 750.672 | 43.061 |
| b_vertical_stripes | 7 | 329.780 | 351.653 | 353.537 | 391.595 | 391.595 | 19.617 |
| c_checkerboard_8px | 7 | 427.932 | 448.574 | 455.000 | 483.921 | 483.921 | 19.432 |
| c_pixel_art_tiles | 7 | 457.153 | 509.220 | 513.707 | 586.366 | 586.366 | 43.833 |
| d_linear_gradient | 7 | 438.198 | 489.605 | 490.884 | 517.126 | 517.126 | 25.260 |
| f_radial_illustration | 7 | 793.109 | 822.218 | 841.097 | 910.020 | 910.020 | 38.020 |
| g_photo_like | 7 | 1002.993 | 1036.402 | 1067.709 | 1214.615 | 1214.615 | 65.220 |
| g_noise | 7 | 965.987 | 1054.634 | 1042.250 | 1084.987 | 1084.987 | 37.924 |

### 5.2 Parseo y render SIC

| Caso | n | mín ms | mediana ms | media ms | p95 ms | máx ms | σ ms |
|---|---|---|---|---|---|---|---|
| a_solid | 15 | 0.088 | 0.099 | 0.105 | 0.121 | 0.181 | 0.021 |
| a_ui_card | 15 | 0.921 | 0.959 | 0.982 | 1.075 | 1.096 | 0.057 |
| b_vertical_stripes | 15 | 58.433 | 79.708 | 79.628 | 82.850 | 95.469 | 6.934 |
| c_checkerboard_8px | 15 | 32.725 | 33.842 | 37.101 | 35.546 | 81.496 | 11.886 |
| c_pixel_art_tiles | 15 | 15.763 | 16.879 | 18.475 | 23.126 | 27.798 | 3.271 |
| d_linear_gradient | 15 | 710.832 | 1185.607 | 1159.640 | 1256.803 | 1315.031 | 140.296 |
| f_radial_illustration | 15 | 302.591 | 387.270 | 382.130 | 412.573 | 413.273 | 27.065 |
| g_photo_like | 15 | 492.956 | 586.129 | 576.832 | 613.709 | 649.203 | 40.502 |
| g_noise | 15 | 503.857 | 580.804 | 583.776 | 621.423 | 661.586 | 36.512 |

### 5.3 Encoders de referencia

| Caso | PNG med ms | PNG p95 ms | WebP med ms | WebP p95 ms |
|---|---|---|---|---|
| a_solid | 1144.548 | 1210.452 | 0.893 | 0.962 |
| a_ui_card | 856.296 | 1096.646 | 1.935 | 3.195 |
| b_vertical_stripes | 937.341 | 1549.273 | 15.437 | 16.134 |
| c_checkerboard_8px | 870.167 | 917.764 | 5.359 | 5.667 |
| c_pixel_art_tiles | 840.886 | 1092.225 | 2.864 | 3.372 |
| d_linear_gradient | 1012.881 | 1478.303 | 8.686 | 8.909 |
| f_radial_illustration | 968.766 | 1468.564 | 33.365 | 34.853 |
| g_photo_like | 983.982 | 1113.145 | 230.417 | 249.868 |
| g_noise | 979.102 | 1250.494 | 28.530 | 28.816 |

## 6. Memoria, throughput y fidelidad

| Caso | Pico compile B | Pico parse/render B | Compile MPix/s | Parse/render MPix/s | SIC exacto | WebP exacto | Píxeles distintos | MAE canal | Error máx |
|---|---|---|---|---|---|---|---|---|---|
| a_solid | 2988518 | 4726873 | 0.193 | 623.640 | True | True | 0 | 0 | 0 |
| a_ui_card | 2991605 | 4727889 | 0.095 | 66.750 | True | True | 0 | 0 | 0 |
| b_vertical_stripes | 2991573 | 4732072 | 0.185 | 0.823 | True | True | 0 | 0 | 0 |
| c_checkerboard_8px | 3100143 | 4732720 | 0.144 | 1.766 | True | True | 0 | 0 | 0 |
| c_pixel_art_tiles | 3062023 | 4769080 | 0.128 | 3.547 | True | True | 0 | 0 | 0 |
| d_linear_gradient | 3059455 | 4726789 | 0.134 | 0.057 | True | True | 0 | 0 | 0 |
| f_radial_illustration | 20580026 | 5645073 | 0.078 | 0.172 | True | True | 0 | 0 | 0 |
| g_photo_like | 35600983 | 6288377 | 0.061 | 0.114 | True | True | 0 | 0 | 0 |
| g_noise | 35804782 | 6299825 | 0.063 | 0.112 | True | True | 0 | 0 | 0 |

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
- `benchmarks/results/2026-08-01_reference_results.json`: datos completos, hashes y métricas sin redondeo.
- `benchmarks/results/2026-08-01_reference_results.csv`: tabla plana para análisis.

```bash
python3 benchmarks/run_reference_benchmarks.py
python3 benchmarks/generate_report.py
```

Requiere Python 3 y `libwebp.so`; no requiere Pillow ni herramientas externas de PNG.

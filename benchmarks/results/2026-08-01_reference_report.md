# SIC v0.1 — Benchmark reproducible del perfil mínimo

**Fecha:** 2026-08-01

**Tipo de ejecución:** harness de referencia reproducible

**Corpus:** 9 imágenes sintéticas deterministas de 256×256 RGBA8

**Comparadores:** PNG lossless, WebP lossless y SIC exacto por runs horizontales

## 1. Objetivo y alcance

Este informe mide de forma explícita el compilador exacto por runs que existe actualmente, no un compilador geométrico ideal. Se registran estructura de entrada, tamaño, bits por píxel, ratios, ahorro, número de instrucciones, distribuciones temporales, memoria trazada, throughput, fidelidad y hashes SHA-256.

Los tamaños SIC son byte-equivalentes al contenedor v0.1 emitido por el algoritmo documentado: header, chunk `CODE`, CRC32, `CLEAR`, runs `FILL_RECT` y `END`. Los tiempos marcados como **reference** corresponden al harness Python y sirven para reproducibilidad/tendencias algorítmicas; **no deben presentarse como rendimiento del runtime .NET**. El runner .NET fue ampliado para recoger las mismas familias de métricas, pero el SDK no está disponible en este contenedor.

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
| b_vertical_stripes | B | 2 | 1.000 | 0.941 | 0.029 | 0.957 | merged-rectangles | SIC | WebP | 10 |
| c_checkerboard_8px | C | 2 | 1.000 | 0.878 | 0.122 | 0.890 | periodic-symbol | PNG | WebP | 1026 |
| c_pixel_art_tiles | C | 6 | 2.289 | 0.929 | 0.071 | 0.934 | periodic-symbol | PNG | WebP | 18 |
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
| b_vertical_stripes | 689 | 52 | 244 | 0.084 | 0.006 | 0.030 | 0.354 | 4.692 | 64.6% | -369.2% |
| c_checkerboard_8px | 875 | 66 | 7356 | 0.107 | 0.008 | 0.898 | 8.407 | 111.455 | -740.7% | -11045.5% |
| c_pixel_art_tiles | 1219 | 200 | 2724 | 0.149 | 0.024 | 0.333 | 2.235 | 13.620 | -123.5% | -1262.0% |
| d_linear_gradient | 666 | 70 | 96 | 0.081 | 0.009 | 0.012 | 0.144 | 1.371 | 85.6% | -37.1% |
| f_radial_illustration | 14102 | 11088 | 918124 | 1.721 | 1.354 | 112.076 | 65.106 | 82.803 | -6410.6% | -8180.3% |
| g_photo_like | 120978 | 97076 | 1561396 | 14.768 | 11.850 | 190.600 | 12.906 | 16.084 | -1190.6% | -1508.4% |
| g_noise | 230370 | 196688 | 1572844 | 28.121 | 24.010 | 191.998 | 6.827 | 7.997 | -582.7% | -699.7% |

**Resultado de tamaño:** el compilador optimizado gana 4/9 casos frente a PNG y 0/9 frente a WebP lossless. La decisión medida elige SIC para sólido, UI, franjas y gradiente cuando el baseline es PNG; con WebP lossless disponible, WebP gana los nueve casos.

### 4.1 Mejora contra el compilador por runs original

| Caso | SIC anterior B | SIC optimizado B | Reducción | Estrategia |
|---|---|---|---|---|
| a_solid | 6196 | 52 | 99.16% | merged-rectangles |
| a_ui_card | 17332 | 292 | 98.32% | merged-rectangles |
| b_vertical_stripes | 98356 | 244 | 99.75% | merged-rectangles |
| c_checkerboard_8px | 196660 | 7356 | 96.26% | periodic-symbol |
| c_pixel_art_tiles | 73780 | 2724 | 96.31% | periodic-symbol |
| d_linear_gradient | 1572916 | 96 | 99.99% | linear-gradient |
| f_radial_illustration | 1249012 | 918124 | 26.49% | merged-rectangles |
| g_photo_like | 1568188 | 1561396 | 0.43% | merged-rectangles |
| g_noise | 1572916 | 1572844 | 0.00% | merged-rectangles |


## 5. Distribuciones temporales del harness de referencia

### 5.1 Compilación SIC

| Caso | n | mín ms | mediana ms | media ms | p95 ms | máx ms | σ ms |
|---|---|---|---|---|---|---|---|
| a_solid | 7 | 331.535 | 334.655 | 345.514 | 377.280 | 377.280 | 16.211 |
| a_ui_card | 7 | 624.027 | 647.966 | 668.371 | 742.207 | 742.207 | 39.910 |
| b_vertical_stripes | 7 | 352.471 | 361.778 | 361.223 | 368.168 | 368.168 | 5.452 |
| c_checkerboard_8px | 7 | 363.366 | 384.999 | 395.445 | 442.508 | 442.508 | 28.393 |
| c_pixel_art_tiles | 7 | 459.123 | 489.927 | 499.417 | 546.294 | 546.294 | 33.878 |
| d_linear_gradient | 7 | 437.850 | 465.747 | 486.848 | 531.096 | 531.096 | 38.096 |
| f_radial_illustration | 7 | 783.600 | 823.876 | 824.962 | 867.088 | 867.088 | 28.163 |
| g_photo_like | 7 | 963.977 | 1029.653 | 1030.071 | 1137.877 | 1137.877 | 58.330 |
| g_noise | 7 | 944.620 | 1019.549 | 1023.916 | 1090.792 | 1090.792 | 44.492 |

### 5.2 Parseo y render SIC

| Caso | n | mín ms | mediana ms | media ms | p95 ms | máx ms | σ ms |
|---|---|---|---|---|---|---|---|
| a_solid | 15 | 0.092 | 0.098 | 0.106 | 0.131 | 0.175 | 0.021 |
| a_ui_card | 15 | 0.913 | 0.947 | 0.950 | 0.985 | 1.002 | 0.029 |
| b_vertical_stripes | 15 | 5.046 | 5.147 | 5.169 | 5.257 | 5.350 | 0.076 |
| c_checkerboard_8px | 15 | 29.554 | 30.897 | 31.571 | 33.446 | 38.812 | 2.106 |
| c_pixel_art_tiles | 15 | 15.840 | 16.280 | 16.462 | 16.881 | 18.114 | 0.550 |
| d_linear_gradient | 15 | 714.617 | 1119.981 | 1099.700 | 1173.253 | 1216.233 | 111.285 |
| f_radial_illustration | 15 | 323.526 | 369.410 | 365.208 | 391.832 | 392.646 | 18.218 |
| g_photo_like | 15 | 465.085 | 586.808 | 571.074 | 609.775 | 611.747 | 41.842 |
| g_noise | 15 | 482.945 | 597.740 | 587.058 | 618.644 | 687.516 | 46.283 |

### 5.3 Encoders de referencia

| Caso | PNG med ms | PNG p95 ms | WebP med ms | WebP p95 ms |
|---|---|---|---|---|
| a_solid | 1169.099 | 1264.839 | 0.901 | 0.975 |
| a_ui_card | 846.182 | 1115.868 | 1.952 | 1.997 |
| b_vertical_stripes | 944.076 | 1434.513 | 14.498 | 14.616 |
| c_checkerboard_8px | 789.623 | 915.315 | 5.340 | 5.520 |
| c_pixel_art_tiles | 764.031 | 1002.592 | 2.863 | 3.473 |
| d_linear_gradient | 935.437 | 1573.874 | 8.868 | 11.483 |
| f_radial_illustration | 943.882 | 1427.709 | 34.809 | 35.584 |
| g_photo_like | 1008.126 | 1117.194 | 169.180 | 179.897 |
| g_noise | 1038.407 | 1195.397 | 31.020 | 33.522 |

## 6. Memoria, throughput y fidelidad

| Caso | Pico compile B | Pico parse/render B | Compile MPix/s | Parse/render MPix/s | SIC exacto | WebP exacto | Píxeles distintos | MAE canal | Error máx |
|---|---|---|---|---|---|---|---|---|---|
| a_solid | 2988518 | 4726873 | 0.190 | 618.514 | True | True | 0 | 0 | 0 |
| a_ui_card | 2991541 | 4727889 | 0.098 | 68.955 | True | True | 0 | 0 | 0 |
| b_vertical_stripes | 2992845 | 4727097 | 0.181 | 12.680 | True | True | 0 | 0 | 0 |
| c_checkerboard_8px | 3107327 | 4740032 | 0.166 | 2.076 | True | True | 0 | 0 | 0 |
| c_pixel_art_tiles | 3062119 | 4769336 | 0.131 | 3.981 | True | True | 0 | 0 | 0 |
| d_linear_gradient | 3059487 | 4726789 | 0.135 | 0.060 | True | True | 0 | 0 | 0 |
| f_radial_illustration | 20580026 | 5645073 | 0.079 | 0.179 | True | True | 0 | 0 | 0 |
| g_photo_like | 35600983 | 6288377 | 0.064 | 0.115 | True | True | 0 | 0 | 0 |
| g_noise | 35804782 | 6299825 | 0.064 | 0.112 | True | True | 0 | 0 | 0 |

Todos los casos SIC y WebP fueron exactos: 0 píxeles distintos, MAE 0 y error máximo 0. El render SIC de referencia vuelve a parsear y verificar el contenedor/CRC en cada repetición. Los hashes completos de RGBA, PNG, WebP y SIC, además de todas las cifras sin redondear, están en el JSON adjunto.

## 7. Lectura por clase

- **Clase A (solid/UI):** la selección de fondo y fusión vertical reducen sólido de 6,196 a 52 bytes y UI de 17,332 a 292 bytes; ambos vencen a PNG.
- **Clase B/C:** franjas baja de 98,356 a 244 bytes y vence a PNG. Checkerboard y pixel art usan símbolos periódicos y mejoran sustancialmente, pero todavía pierden contra PNG/WebP.
- **Clase D (gradiente):** la detección exacta de `FILL_LINEAR_GRADIENT` reduce 1,572,916 bytes/65,538 instrucciones a 96 bytes/3 instrucciones y vence a PNG.
- **Clase F/G:** la fusión 2D reduce parcialmente la ilustración; fotografía y ruido siguen siendo rechazos naturales para SIC.
- **WebP lossless:** domina este corpus sintético; su mejor resultado es 44 bytes en sólido y el peor 196,688 bytes en ruido.

## 8. Implicaciones de ingeniería verificables

1. Las cuatro debilidades prioritarias quedaron convertidas en candidatos verificables: fondo dominante, fusión 2D, gradiente exacto y símbolo periódico.
2. La selección final compara bytes serializados de candidatos que fueron renderizados y verificados exactamente.
3. El selector debe conservar la medición de baselines reales: las features solas sirven para preselección, no para decidir almacenamiento.
4. El próximo salto para checkerboard/pixel art es reducir el overhead de cada instancia de símbolo o añadir patrones `PATT`.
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

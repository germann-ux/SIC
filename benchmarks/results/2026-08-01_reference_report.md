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

| Caso | Clase | Colores | Entropía bpp | Repetición H | Variación local | Score | Selector | Instrucciones |
|---|---|---|---|---|---|---|---|---|
| a_solid | A | 1 | -0.000 | 1.000 | 0.000 | 1.000 | SIC | 258 |
| a_ui_card | A | 5 | 1.758 | 0.993 | 0.012 | 0.990 | SIC | 722 |
| b_vertical_stripes | B | 2 | 1.000 | 0.941 | 0.029 | 0.957 | SIC | 4098 |
| c_checkerboard_8px | C | 2 | 1.000 | 0.878 | 0.122 | 0.890 | SIC | 8194 |
| c_pixel_art_tiles | C | 6 | 2.289 | 0.929 | 0.071 | 0.934 | SIC | 3074 |
| d_linear_gradient | D | 256 | 8.000 | 0.000 | 0.500 | 0.175 | PNG | 65538 |
| f_radial_illustration | F | 255 | 7.682 | 0.207 | 0.793 | 0.186 | PNG | 52042 |
| g_photo_like | G | 60915 | 15.842 | 0.003 | 0.996 | 0.003 | PNG | 65341 |
| g_noise | G | 65413 | 15.996 | 0.000 | 1.000 | 0.000 | PNG | 65538 |

## 4. Tamaños, densidad y comparativas

Un ratio menor que 1 favorece a SIC. Un ahorro negativo significa que SIC ocupa más que el baseline.

| Caso | PNG B | WebP B | SIC B | PNG bpp | WebP bpp | SIC bpp | SIC/PNG | SIC/WebP | Δ SIC vs PNG | Δ SIC vs WebP |
|---|---|---|---|---|---|---|---|---|---|---|
| a_solid | 665 | 44 | 6196 | 0.081 | 0.005 | 0.756 | 9.317 | 140.818 | -831.7% | -13981.8% |
| a_ui_card | 764 | 116 | 17332 | 0.093 | 0.014 | 2.116 | 22.686 | 149.414 | -2168.6% | -14841.4% |
| b_vertical_stripes | 689 | 52 | 98356 | 0.084 | 0.006 | 12.006 | 142.752 | 1891.462 | -14175.2% | -189046.2% |
| c_checkerboard_8px | 875 | 66 | 196660 | 0.107 | 0.008 | 24.006 | 224.754 | 2979.697 | -22375.4% | -297869.7% |
| c_pixel_art_tiles | 1219 | 200 | 73780 | 0.149 | 0.024 | 9.006 | 60.525 | 368.900 | -5952.5% | -36790.0% |
| d_linear_gradient | 671 | 94 | 1572916 | 0.082 | 0.011 | 192.006 | 2344.137 | 16733.149 | -234313.7% | -1673214.9% |
| f_radial_illustration | 14102 | 11088 | 1249012 | 1.721 | 1.354 | 152.467 | 88.570 | 112.645 | -8757.0% | -11164.5% |
| g_photo_like | 120978 | 97076 | 1568188 | 14.768 | 11.850 | 191.429 | 12.963 | 16.154 | -1196.3% | -1515.4% |
| g_noise | 230370 | 196688 | 1572916 | 28.121 | 24.010 | 192.006 | 6.828 | 7.997 | -582.8% | -699.7% |

**Resultado de tamaño:** el compilador actual no gana ningún caso: 0/9 frente a PNG y 0/9 frente a WebP lossless. Esto no refuta el formato SIC; identifica una deficiencia concreta del compilador por runs: no fusiona runs verticales ni reconoce formas/gradientes/símbolos. El caso sólido genera 256 rectángulos, cuando una representación consciente de geometría necesitaría solamente `CLEAR`/`END`.

## 5. Distribuciones temporales del harness de referencia

### 5.1 Compilación SIC

| Caso | n | mín ms | mediana ms | media ms | p95 ms | máx ms | σ ms |
|---|---|---|---|---|---|---|---|
| a_solid | 7 | 87.747 | 89.695 | 89.442 | 90.383 | 90.383 | 0.863 |
| a_ui_card | 7 | 90.401 | 91.949 | 91.936 | 93.291 | 93.291 | 0.934 |
| b_vertical_stripes | 7 | 116.966 | 122.485 | 128.793 | 143.687 | 143.687 | 11.200 |
| c_checkerboard_8px | 7 | 142.798 | 155.290 | 153.524 | 162.735 | 162.735 | 6.447 |
| c_pixel_art_tiles | 7 | 107.693 | 113.568 | 114.627 | 123.866 | 123.866 | 5.397 |
| d_linear_gradient | 7 | 559.039 | 636.552 | 639.204 | 692.649 | 692.649 | 48.135 |
| f_radial_illustration | 7 | 448.492 | 491.943 | 507.108 | 567.849 | 567.849 | 48.323 |
| g_photo_like | 7 | 536.470 | 630.238 | 624.044 | 691.558 | 691.558 | 59.524 |
| g_noise | 7 | 546.260 | 641.414 | 635.377 | 705.553 | 705.553 | 60.147 |

### 5.2 Parseo y render SIC

| Caso | n | mín ms | mediana ms | media ms | p95 ms | máx ms | σ ms |
|---|---|---|---|---|---|---|---|
| a_solid | 15 | 2.854 | 2.909 | 2.944 | 3.026 | 3.352 | 0.116 |
| a_ui_card | 15 | 7.789 | 10.821 | 10.322 | 10.980 | 11.033 | 0.971 |
| b_vertical_stripes | 15 | 45.171 | 64.093 | 62.447 | 67.048 | 74.184 | 6.967 |
| c_checkerboard_8px | 15 | 90.337 | 122.840 | 119.168 | 129.200 | 140.291 | 12.150 |
| c_pixel_art_tiles | 15 | 33.513 | 45.782 | 44.509 | 47.970 | 50.996 | 4.365 |
| d_linear_gradient | 15 | 713.307 | 946.000 | 915.791 | 993.347 | 1001.379 | 85.557 |
| f_radial_illustration | 15 | 564.680 | 798.933 | 782.221 | 911.371 | 911.918 | 87.869 |
| g_photo_like | 15 | 684.581 | 967.622 | 919.754 | 993.069 | 1007.309 | 93.896 |
| g_noise | 15 | 724.799 | 959.097 | 933.383 | 1019.835 | 1024.477 | 86.141 |

### 5.3 Encoders de referencia

| Caso | PNG med ms | PNG p95 ms | WebP med ms | WebP p95 ms |
|---|---|---|---|---|
| a_solid | 1129.105 | 1271.937 | 0.899 | 0.952 |
| a_ui_card | 883.793 | 1148.139 | 1.948 | 2.029 |
| b_vertical_stripes | 870.287 | 1406.405 | 14.457 | 14.491 |
| c_checkerboard_8px | 808.039 | 1003.166 | 5.298 | 5.384 |
| c_pixel_art_tiles | 825.079 | 1105.190 | 2.927 | 3.142 |
| d_linear_gradient | 945.217 | 1394.942 | 19.077 | 20.867 |
| f_radial_illustration | 1027.139 | 1469.642 | 35.393 | 37.099 |
| g_photo_like | 987.691 | 1028.525 | 179.052 | 192.699 |
| g_noise | 978.573 | 1184.389 | 27.867 | 30.683 |

## 6. Memoria, throughput y fidelidad

| Caso | Pico compile B | Pico parse/render B | Compile MPix/s | Parse/render MPix/s | SIC exacto | WebP exacto | Píxeles distintos | MAE canal | Error máx |
|---|---|---|---|---|---|---|---|---|---|
| a_solid | 67478 | 1055142 | 0.733 | 22.260 | True | True | 0 | 0 | 0 |
| a_ui_card | 187293 | 1066622 | 0.713 | 6.349 | True | True | 0 | 0 | 0 |
| b_vertical_stripes | 1455690 | 1147646 | 0.509 | 1.049 | True | True | 0 | 0 | 0 |
| c_checkerboard_8px | 2915864 | 1245918 | 0.427 | 0.550 | True | True | 0 | 0 | 0 |
| c_pixel_art_tiles | 1098565 | 1123070 | 0.572 | 1.472 | True | True | 0 | 0 | 0 |
| d_linear_gradient | 23441742 | 2622174 | 0.103 | 0.072 | True | True | 0 | 0 | 0 |
| f_radial_illustration | 18603031 | 2298302 | 0.129 | 0.084 | True | True | 0 | 0 | 0 |
| g_photo_like | 23379884 | 2617478 | 0.105 | 0.071 | True | True | 0 | 0 | 0 |
| g_noise | 23441742 | 2622206 | 0.103 | 0.070 | True | True | 0 | 0 | 0 |

Todos los casos SIC y WebP fueron exactos: 0 píxeles distintos, MAE 0 y error máximo 0. El render SIC de referencia vuelve a parsear y verificar el contenedor/CRC en cada repetición. Los hashes completos de RGBA, PNG, WebP y SIC, además de todas las cifras sin redondear, están en el JSON adjunto.

## 7. Lectura por clase

- **Clase A (solid/UI):** las features detectan correctamente alta estructura, pero el compilador no la explota vertical ni semánticamente. Los ratios SIC/PNG son 9.317 y 22.686.
- **Clase B/C (stripes, checkerboard, pixel art):** la repetición es alta, pero cada cambio horizontal se repite por fila. La falta de símbolos y fusión 2D eleva el stream a 3,074–8,194 instrucciones.
- **Clase D (gradiente):** aunque la ISA tiene gradiente lineal, el compilador por runs emite 65,538 instrucciones. Es la señal más clara de que debe detectarse `FILL_LINEAR_GRADIENT`.
- **Clase F/G:** el selector rechaza correctamente radial/photo/noise para SIC bajo las features actuales. SIC queda entre 6.828× y 88.570× el PNG.
- **WebP lossless:** domina este corpus sintético; su mejor resultado es 44 bytes en sólido y el peor 196,688 bytes en ruido.

## 8. Implicaciones de ingeniería verificables

1. Añadir fusión vertical de runs idénticos antes de cualquier optimización avanzada.
2. Detectar fondo uniforme y sustituirlo por `CLEAR`.
3. Detectar gradientes lineales antes de degradar a runs.
4. Extraer regiones rectangulares y símbolos repetidos en UI/pixel art.
5. Hacer que el selector estime el tamaño **producido por el compilador real**: actualmente recomienda SIC en 5/9 casos, pero SIC no gana ninguno.
6. Mantener el rechazo de fotografía/ruido y medir siempre por clase.
7. Ejecutar el runner .NET en CI o en una máquina con SDK para separar coste del algoritmo, parser, validación y renderer nativos.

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

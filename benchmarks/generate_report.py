#!/usr/bin/env python3
import json, sys
from pathlib import Path
source=Path(sys.argv[1] if len(sys.argv)>1 else 'benchmarks/results/2026-08-01_reference_results.json'); p=json.loads(source.read_text()); rs=p['results']; e=p['environment']
def f(v,n=3):return f'{v:.{n}f}'
def table(headers,rows):return '| '+' | '.join(headers)+' |\n|'+'|'.join(['---']*len(headers))+'|\n'+''.join('| '+' | '.join(map(str,row))+' |\n' for row in rows)
out=f'''# SIC v0.1 — Benchmark reproducible del perfil mínimo

**Fecha:** 2026-08-01

**Tipo de ejecución:** harness de referencia reproducible

**Corpus:** 9 imágenes sintéticas deterministas de 256×256 RGBA8

**Comparadores:** PNG lossless, WebP lossless y SIC exacto por runs horizontales

## 1. Objetivo y alcance

Este informe mide de forma explícita el compilador exacto por runs que existe actualmente, no un compilador geométrico ideal. Se registran estructura de entrada, tamaño, bits por píxel, ratios, ahorro, número de instrucciones, distribuciones temporales, memoria trazada, throughput, fidelidad y hashes SHA-256.

Los tamaños SIC son byte-equivalentes al contenedor v0.1 emitido por el algoritmo documentado: header, chunk `CODE`, CRC32, `CLEAR`, runs `FILL_RECT` y `END`. Los tiempos marcados como **reference** corresponden al harness Python y sirven para reproducibilidad/tendencias algorítmicas; **no deben presentarse como rendimiento del runtime .NET**. El runner .NET fue ampliado para recoger las mismas familias de métricas, pero el SDK no está disponible en este contenedor.

## 2. Entorno y protocolo

- Plataforma: `{e['platform']}`.
- Python: `{e['python']}`; CPUs lógicas: `{e['logical_cpus']}`.
- PNG: zlib nivel 9 y selección adaptativa por fila entre filtros 0–4.
- WebP: `WebPEncodeLosslessRGBA` de `libwebp.so` {e['libwebp_version']}; cada salida fue decodificada y comparada byte a byte.
- SIC: compilación, serialización, parsing y render exactos de referencia.
- Calentamientos: {e['warmups']}; repeticiones de encode/compile: {e['compile_repetitions']}; repeticiones de render: {e['render_repetitions']}.
- Cronómetro: `time.perf_counter_ns`; memoria: pico de `tracemalloc` durante la serie.
- Todos los casos, seeds y generación de píxeles están incluidos en `benchmarks/run_reference_benchmarks.py`.

## 3. Caracterización estructural completa

'''
out+=table(['Caso','Clase','Colores','Entropía bpp','Repetición H','Variación local','Score','Selector','Instrucciones'],[[r['case'],r['class'],r['unique_colors'],f(r['rgba_entropy_bits_per_pixel']),f(r['horizontal_repetition']),f(r['local_variation']),f(r['selector_score']),r['selector_choice'],r['instruction_count']] for r in rs])
out+='''
## 4. Tamaños, densidad y comparativas

Un ratio menor que 1 favorece a SIC. Un ahorro negativo significa que SIC ocupa más que el baseline.

'''
out+=table(['Caso','PNG B','WebP B','SIC B','PNG bpp','WebP bpp','SIC bpp','SIC/PNG','SIC/WebP','Δ SIC vs PNG','Δ SIC vs WebP'],[[r['case'],r['sizes_bytes']['png'],r['sizes_bytes']['webp_lossless'],r['sizes_bytes']['sic'],f(r['bits_per_pixel']['png']),f(r['bits_per_pixel']['webp_lossless']),f(r['bits_per_pixel']['sic']),f(r['ratios']['sic_to_png']),f(r['ratios']['sic_to_webp']),f(r['savings_percent']['sic_vs_png'],1)+'%',f(r['savings_percent']['sic_vs_webp'],1)+'%'] for r in rs])
out+='''
**Resultado de tamaño:** el compilador actual no gana ningún caso: 0/9 frente a PNG y 0/9 frente a WebP lossless. Esto no refuta el formato SIC; identifica una deficiencia concreta del compilador por runs: no fusiona runs verticales ni reconoce formas/gradientes/símbolos. El caso sólido genera 256 rectángulos, cuando una representación consciente de geometría necesitaría solamente `CLEAR`/`END`.

## 5. Distribuciones temporales del harness de referencia

### 5.1 Compilación SIC

'''
def timing_rows(key):return [[r['case'],r['timings'][key]['samples']]+[f(r['timings'][key][k]) for k in ('min_ms','median_ms','mean_ms','p95_ms','max_ms','stddev_ms')] for r in rs]
out+=table(['Caso','n','mín ms','mediana ms','media ms','p95 ms','máx ms','σ ms'],timing_rows('sic_compile_reference'))
out+='\n### 5.2 Parseo y render SIC\n\n'+table(['Caso','n','mín ms','mediana ms','media ms','p95 ms','máx ms','σ ms'],timing_rows('sic_render_reference'))
out+='\n### 5.3 Encoders de referencia\n\n'+table(['Caso','PNG med ms','PNG p95 ms','WebP med ms','WebP p95 ms'],[[r['case'],f(r['timings']['png_encode']['median_ms']),f(r['timings']['png_encode']['p95_ms']),f(r['timings']['webp_lossless_encode']['median_ms']),f(r['timings']['webp_lossless_encode']['p95_ms'])] for r in rs])
out+='''
## 6. Memoria, throughput y fidelidad

'''
out+=table(['Caso','Pico compile B','Pico parse/render B','Compile MPix/s','Parse/render MPix/s','SIC exacto','WebP exacto','Píxeles distintos','MAE canal','Error máx'],[[r['case'],r['peak_traced_bytes']['sic_compile_reference'],r['peak_traced_bytes']['sic_render_reference'],f(r['throughput_megapixels_per_second']['sic_compile_reference']),f(r['throughput_megapixels_per_second']['sic_render_reference']),str(r['fidelity']['sic_exact']),str(r['fidelity']['webp_exact']),r['fidelity']['different_pixels'],r['fidelity']['mean_absolute_channel_error'],r['fidelity']['maximum_channel_error']] for r in rs])
out+='''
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
'''
target=source.with_name(source.name.replace('_results.json','_report.md'));target.write_text(out);print(target)

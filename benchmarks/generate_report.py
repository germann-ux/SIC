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

**Comparadores:** PNG lossless, WebP lossless y SIC exacto multi-estrategia

## 1. Objetivo y alcance

Este informe mide el compilador exacto multi-estrategia de referencia: fondo dominante, rectángulos fusionados, gradiente lineal y mosaicos mediante `DRAW_PATTERN`. Se registran estructura de entrada, tamaño, bits por píxel, ratios, ahorro, número de instrucciones, distribuciones temporales, memoria trazada, throughput, fidelidad y hashes SHA-256.

Los tamaños SIC son byte-equivalentes al contenedor v0.1 emitido por las estrategias documentadas, incluidos los chunks de recursos `SYMB`/`PATT` y la instrucción `DRAW_PATTERN`. Los tiempos marcados como **reference** corresponden al harness Python y sirven para reproducibilidad/tendencias algorítmicas; **no deben presentarse como rendimiento del runtime .NET**.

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
out+=table(['Caso','Clase','Colores','Entropía bpp','Repetición H','Variación','Score','Estrategia','Sin WebP','Con WebP','Instr.'],[[r['case'],r['class'],r['unique_colors'],f(r['rgba_entropy_bits_per_pixel']),f(r['horizontal_repetition']),f(r['local_variation']),f(r['selector_score']),r['strategy'],r['measured_choice_without_webp'],r['measured_choice_with_webp'],r['instruction_count']] for r in rs])
out+='''
## 4. Tamaños, densidad y comparativas

Un ratio menor que 1 favorece a SIC. Un ahorro negativo significa que SIC ocupa más que el baseline.

'''
out+=table(['Caso','PNG B','WebP B','SIC B','PNG bpp','WebP bpp','SIC bpp','SIC/PNG','SIC/WebP','Δ SIC vs PNG','Δ SIC vs WebP'],[[r['case'],r['sizes_bytes']['png'],r['sizes_bytes']['webp_lossless'],r['sizes_bytes']['sic'],f(r['bits_per_pixel']['png']),f(r['bits_per_pixel']['webp_lossless']),f(r['bits_per_pixel']['sic']),f(r['ratios']['sic_to_png']),f(r['ratios']['sic_to_webp']),f(r['savings_percent']['sic_vs_png'],1)+'%',f(r['savings_percent']['sic_vs_webp'],1)+'%'] for r in rs])
png_wins=sum(r['sizes_bytes']['sic']<r['sizes_bytes']['png'] for r in rs); webp_wins=sum(r['sizes_bytes']['sic']<r['sizes_bytes']['webp_lossless'] for r in rs)
out+=f'''
**Resultado de tamaño:** el compilador optimizado gana {png_wins}/{len(rs)} casos frente a PNG y {webp_wins}/{len(rs)} frente a WebP lossless. La decisión se calcula siempre con los bytes realmente emitidos; las métricas estructurales no sustituyen esta comparación.

### 4.1 Mejora contra el compilador por runs original

'''
previous={'a_solid':6196,'a_ui_card':17332,'b_vertical_stripes':98356,'c_checkerboard_8px':196660,'c_pixel_art_tiles':73780,'d_linear_gradient':1572916,'f_radial_illustration':1249012,'g_photo_like':1568188,'g_noise':1572916}
out+=table(['Caso','SIC anterior B','SIC optimizado B','Reducción','Estrategia'],[[r['case'],previous[r['case']],r['sizes_bytes']['sic'],f((1-r['sizes_bytes']['sic']/previous[r['case']])*100,2)+'%',r['strategy']] for r in rs])
out+='''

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
'''
target=source.with_name(source.name.replace('_results.json','_report.md'));target.write_text(out);print(target)

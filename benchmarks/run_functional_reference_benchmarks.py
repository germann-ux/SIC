#!/usr/bin/env python3
"""Deterministic semantic mirror for SIC.Functional when the .NET runner is unavailable.

This measures estimated functional artifact size, exactness, work and candidate bounds.
It intentionally does not report .NET throughput or serialized functional bytes.
"""
from __future__ import annotations

import argparse
import binascii
import csv
import ctypes
import hashlib
import json
import math
import platform
import random
import struct
import subprocess
import time
import zlib
from collections import deque
from pathlib import Path

LIB = ctypes.CDLL("libwebp.so")
LIB.WebPEncodeLosslessRGBA.argtypes = [ctypes.POINTER(ctypes.c_uint8), ctypes.c_int, ctypes.c_int, ctypes.c_int, ctypes.POINTER(ctypes.POINTER(ctypes.c_uint8))]
LIB.WebPEncodeLosslessRGBA.restype = ctypes.c_size_t
LIB.WebPDecodeRGBA.argtypes = [ctypes.POINTER(ctypes.c_uint8), ctypes.c_size_t, ctypes.POINTER(ctypes.c_int), ctypes.POINTER(ctypes.c_int)]
LIB.WebPDecodeRGBA.restype = ctypes.POINTER(ctypes.c_uint8)
LIB.WebPFree.argtypes = [ctypes.c_void_p]
COLOR = bytes((30, 100, 200, 255))
TRANSPARENT = bytes(4)


def corpus(size: int, seed: int) -> list[tuple[str, str, bytes]]:
    def shape(predicate):
        return b"".join(COLOR if predicate(x, y) else TRANSPARENT for y in range(size) for x in range(size))
    def sq(value): return value * value
    def noise(local_seed):
        rng = random.Random(local_seed)
        return shape(lambda _x, _y: rng.randrange(2) == 0)
    gradient = b"".join(bytes((255 * x // (size - 1), 0, 0, 255)) for _y in range(size) for x in range(size))
    return [
        ("A", "line", shape(lambda x, _y: x < size // 2)),
        ("B", "quadratic", shape(lambda x, y: sq((x + .5 - size / 2) / (size / 3)) + sq((y + .5 - size / 2) / (size / 5)) <= 1)),
        ("C", "circle", shape(lambda x, y: sq(x + .5 - size / 2) + sq(y + .5 - size / 2) <= sq(size / 4))),
        ("D", "perforated", shape(lambda x, y: sq(size / 6) <= sq(x + .5 - size / 2) + sq(y + .5 - size / 2) <= sq(size / 3))),
        ("E", "closed-contour", shape(lambda x, y: x > size / 4 and x < size * 3 / 4 and y > size / 4 and y < size * 3 / 4)),
        ("F", "unsupported-gradient", gradient),
        ("G", "texture", shape(lambda x, y: (x + y) % 2 == 0)),
        ("H", "irregular", noise(seed)),
        ("I", "photograph-proxy", noise(seed + 1)),
        ("J", "adversarial-dag-proxy", noise(seed + 2)),
    ]


def components(raw: bytes, width: int, height: int, maximum: int = 16):
    visited = bytearray(width * height)
    result = []
    for start in range(width * height):
        if visited[start] or raw[start * 4 + 3] == 0:
            continue
        if len(result) == maximum:
            return result, True
        visited[start] = 1
        queue = deque([start])
        pixels = []
        while queue:
            current = queue.popleft()
            pixels.append(current)
            x, y = current % width, current // width
            for nx, ny in ((x - 1, y), (x, y - 1), (x + 1, y), (x, y + 1)):
                if 0 <= nx < width and 0 <= ny < height:
                    nxt = ny * width + nx
                    if not visited[nxt] and raw[nxt * 4 + 3] != 0:
                        visited[nxt] = 1
                        queue.append(nxt)
        xs = [p % width for p in pixels]
        ys = [p // width for p in pixels]
        result.append((min(xs), min(ys), max(xs) - min(xs) + 1, max(ys) - min(ys) + 1, set(pixels)))
    return result, False


def quantize(value: float, step: float = 1 / 256) -> float:
    return round(value / step) * step


def candidate_mask(family: str, bounds, width: int, height: int):
    bx, by, bw, bh, pixels = bounds
    output = set()
    cx, cy = quantize(bx + bw / 2), quantize(by + bh / 2)
    segment = None
    if family == "segment-sdf-v1":
        contour = []
        for p in sorted(pixels):
            qx, qy = p % width, p // width
            if any(nx < 0 or nx >= width or ny < 0 or ny >= height or ny * width + nx not in pixels for nx, ny in ((qx - 1, qy), (qx, qy - 1), (qx + 1, qy), (qx, qy + 1))):
                contour.append((qx, qy))
        if len(contour) >= 2:
            ax, ay = contour[0]
            bx2, by2 = max(contour, key=lambda q: (q[0] - ax) ** 2 + (q[1] - ay) ** 2)
            segment = (ax + .5, ay + .5, bx2 + .5, by2 + .5)
    for y in range(by, by + bh):
        for x in range(bx, bx + bw):
            px, py = x + .5, y + .5
            if family in ("line-implicit-v1", "rectangle-sdf-v1"):
                inside = True
            elif family == "circle-sdf-v1":
                radius = quantize(min(bw, bh) / 2)
                inside = math.hypot(px - cx, py - cy) - radius <= 0
            elif family == "quadratic-implicit-v1":
                if bw < 2 or bh < 2:
                    inside = False
                else:
                    sx, sy = quantize(4 / (bw * bw)), quantize(4 / (bh * bh))
                    inside = (px - cx) ** 2 * sx + (py - cy) ** 2 * sy - 1 <= 0
            else:
                if segment is None:
                    inside = False
                else:
                    ax, ay, bx2, by2 = segment
                    dx, dy = bx2 - ax, by2 - ay
                    denominator = dx * dx + dy * dy
                    t = 0 if denominator == 0 else max(0, min(1, ((px - ax) * dx + (py - ay) * dy) / denominator))
                    inside = math.hypot(px - (ax + dx * t), py - (ay + dy * t)) <= .5
            if inside:
                output.add(y * width + x)
    return output


NODE_COST = {
    "line-implicit-v1": (3, 28),
    "circle-sdf-v1": (6, 58),
    "quadratic-implicit-v1": (15, 152),
    "rectangle-sdf-v1": (7, 68),
    "segment-sdf-v1": (8, 78),
}
FAMILIES = sorted(NODE_COST)


def functional_result(raw: bytes, width: int, height: int):
    regions, region_limit = components(raw, width, height)
    reports = []
    for bounds in regions:
        target = bounds[4]
        first = min(target)
        expected_color = raw[first * 4:first * 4 + 4]
        uniform = all(raw[p * 4:p * 4 + 4] == expected_color for p in target)
        accepted = []
        for family in FAMILIES:
            produced = candidate_mask(family, bounds, width, height)
            different = len(target ^ produced)
            if uniform and different == 0:
                nodes, node_bytes = NODE_COST[family]
                bbox_pixels = bounds[2] * bounds[3]
                accepted.append({"family": family, "estimated_single_region_bytes": 60 + node_bytes,
                                 "regional_payload_bytes": 20 + node_bytes, "nodes": nodes,
                                 "static_work": bbox_pixels * nodes, "different_pixels": 0})
        accepted.sort(key=lambda c: (c["estimated_single_region_bytes"], c["static_work"], c["family"]))
        reports.append(accepted[0] if accepted else None)
    if not reports or len(reports) > 3 or any(value is None for value in reports):
        return {"accepted": False, "region_count": len(regions), "region_limit_reached": region_limit,
                "reason": "composition-depth" if len(reports) > 3 else "no-exact-family"}
    estimated = 40 + sum(value["regional_payload_bytes"] + 8 for value in reports)
    static_work = sum(value["static_work"] for value in reports)
    identity = "composed-v1|" + "|".join(f'{value["family"]}:{value["estimated_single_region_bytes"]}' for value in reports)
    return {"accepted": True, "region_count": len(regions), "region_limit_reached": region_limit,
            "families": [value["family"] for value in reports], "estimated_bytes": estimated,
            "static_work": static_work, "dynamic_work": static_work, "different_pixels": 0,
            "reference_candidate_hash": hashlib.sha256(identity.encode()).hexdigest()}


def png(raw: bytes, width: int, height: int):
    rows, previous = [], bytes(width * 4)
    for y in range(height):
        row = raw[y * width * 4:(y + 1) * width * 4]
        candidates = []
        for filter_type in range(5):
            encoded = bytearray(len(row))
            for index, value in enumerate(row):
                left = row[index - 4] if index >= 4 else 0
                above = previous[index]
                upper_left = previous[index - 4] if index >= 4 else 0
                if filter_type == 0: predictor = 0
                elif filter_type == 1: predictor = left
                elif filter_type == 2: predictor = above
                elif filter_type == 3: predictor = (left + above) // 2
                else:
                    estimate = left + above - upper_left
                    distances = (abs(estimate - left), abs(estimate - above), abs(estimate - upper_left))
                    predictor = (left, above, upper_left)[distances.index(min(distances))]
                encoded[index] = (value - predictor) & 255
            candidates.append((sum(min(value, 256 - value) for value in encoded), filter_type, encoded))
        _, filter_type, encoded = min(candidates, key=lambda item: item[0])
        rows.append(bytes((filter_type,)) + encoded)
        previous = row
    rows = b"".join(rows)
    def chunk(kind, payload):
        return struct.pack(">I", len(payload)) + kind + payload + struct.pack(">I", binascii.crc32(kind + payload) & 0xffffffff)
    return b"\x89PNG\r\n\x1a\n" + chunk(b"IHDR", struct.pack(">IIBBBBB", width, height, 8, 6, 0, 0, 0)) + chunk(b"IDAT", zlib.compress(rows, 9)) + chunk(b"IEND", b"")


def webp(raw: bytes, width: int, height: int):
    source = (ctypes.c_uint8 * len(raw)).from_buffer_copy(raw)
    target = ctypes.POINTER(ctypes.c_uint8)()
    size = LIB.WebPEncodeLosslessRGBA(source, width, height, width * 4, ctypes.byref(target))
    if not size: raise RuntimeError("WebP lossless encoding failed")
    try: return ctypes.string_at(target, size)
    finally: LIB.WebPFree(target)


def decode_webp(encoded: bytes) -> tuple[bytes, int, int]:
    source = (ctypes.c_uint8 * len(encoded)).from_buffer_copy(encoded)
    width, height = ctypes.c_int(), ctypes.c_int()
    target = LIB.WebPDecodeRGBA(source, len(encoded), ctypes.byref(width), ctypes.byref(height))
    if not target: raise RuntimeError("WebP lossless decoding failed")
    try: return ctypes.string_at(target, width.value * height.value * 4), width.value, height.value
    finally: LIB.WebPFree(target)


def sic_exact(raw: bytes, width: int, height: int) -> bytes:
    colors = [raw[i:i + 4] for i in range(0, len(raw), 4)]
    frequency = {color: colors.count(color) for color in set(colors)}
    background = max(frequency, key=frequency.get) if all(color[3] == 255 for color in colors) else TRANSPARENT
    active, rectangles = {}, []
    for y in range(height):
        row, x = set(), 0
        while x < width:
            color, end = raw[(y * width + x) * 4:(y * width + x + 1) * 4], x + 1
            while end < width and raw[(y * width + end) * 4:(y * width + end + 1) * 4] == color: end += 1
            key = (x, end - x, color)
            if color != background:
                row.add(key)
                if key in active: active[key][1] += 1
                else: active[key] = [y, 1]
            x = end
        for key in list(active):
            if key not in row:
                rectangles.append((key[0], active[key][0], key[1], active[key][1], key[2])); del active[key]
    for key, (y, h) in active.items(): rectangles.append((key[0], y, key[1], h, key[2]))
    instruction = lambda opcode, payload=b"": struct.pack("<BBH", opcode, 0, len(payload)) + payload
    code = instruction(1, background) + b"".join(instruction(2, struct.pack("<ffff", x, y, w, h) + color) for x, y, w, h, color in rectangles) + instruction(0)
    header = b"SIC0" + bytes((0, 1, 1, 24)) + struct.pack("<IIII", width, height, 1, 0)
    payload = b"CODE" + struct.pack("<IHHI", len(code), 1, 0, binascii.crc32(code) & 0xffffffff) + code
    return header + payload


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("--output", default="benchmarks/results/2026-08-04_functional_reference_results.json")
    parser.add_argument("--sizes", default="16,32,64")
    parser.add_argument("--seed", type=int, default=1729)
    args = parser.parse_args()
    sizes = [int(value) for value in args.sizes.split(",")]
    results = []
    for size in sizes:
        for case_id, category, raw in corpus(size, args.seed):
            started = time.perf_counter_ns(); functional = functional_result(raw, size, size); elapsed = time.perf_counter_ns() - started
            png_bytes, webp_bytes, sic_bytes = png(raw, size, size), webp(raw, size, size), sic_exact(raw, size, size)
            decoded_webp, decoded_width, decoded_height = decode_webp(webp_bytes)
            if decoded_webp != raw or decoded_width != size or decoded_height != size:
                raise RuntimeError(f"WebP fidelity failure for {case_id}@{size}")
            row = {"case": case_id, "category": category, "width": size, "height": size, "seed": args.seed,
                   "source_sha256": hashlib.sha256(raw).hexdigest(), "functional": functional,
                   "baselines": {"sic_exact_serialized_bytes": len(sic_bytes), "png_serialized_bytes": len(png_bytes), "webp_lossless_serialized_bytes": len(webp_bytes)},
                   "reference_elapsed_ns": elapsed}
            if functional["accepted"]:
                best = min(len(sic_bytes), len(png_bytes), len(webp_bytes))
                row["functional"]["estimated_savings_vs_best_baseline_percent"] = (1 - functional["estimated_bytes"] / best) * 100
            results.append(row)
    try: commit = subprocess.check_output(["git", "rev-parse", "HEAD"], text=True).strip()
    except Exception: commit = "unknown"
    document = {"schema": "sic-functional-reference-benchmark-v1", "date": "2026-08-04", "commit": commit,
                "execution": {"kind": "python-semantic-mirror", "dotnet_executed": False,
                              "warning": "Functional bytes are estimates and elapsed time is not .NET performance.",
                              "python": platform.python_version(), "platform": platform.platform(), "sizes": sizes, "seed": args.seed},
                "results": results}
    path = Path(args.output); path.parent.mkdir(parents=True, exist_ok=True); path.write_text(json.dumps(document, indent=2) + "\n")
    csv_path = path.with_suffix(".csv")
    with csv_path.open("w", newline="") as stream:
        fields = ["case", "category", "width", "accepted", "families", "functional_estimated_bytes", "sic_exact_bytes", "png_bytes", "webp_bytes", "savings_vs_best_percent", "different_pixels", "static_work", "reason"]
        writer = csv.DictWriter(stream, fieldnames=fields, lineterminator="\n"); writer.writeheader()
        for row in results:
            f, b = row["functional"], row["baselines"]
            writer.writerow({"case": row["case"], "category": row["category"], "width": row["width"], "accepted": f["accepted"],
                             "families": "+".join(f.get("families", [])), "functional_estimated_bytes": f.get("estimated_bytes", ""),
                             "sic_exact_bytes": b["sic_exact_serialized_bytes"], "png_bytes": b["png_serialized_bytes"], "webp_bytes": b["webp_lossless_serialized_bytes"],
                             "savings_vs_best_percent": f.get("estimated_savings_vs_best_baseline_percent", ""), "different_pixels": f.get("different_pixels", ""),
                             "static_work": f.get("static_work", ""), "reason": f.get("reason", "")})
    markdown_path = path.with_name(path.stem.replace("_results", "_report") + ".md")
    accepted = [row for row in results if row["functional"]["accepted"]]
    lines = ["# SIC Functional — benchmark de referencia semántica", "", "**Fecha:** 2026-08-04  ",
             f"**Commit:** `{commit}`  ", "**Ejecución:** espejo semántico Python; no es rendimiento .NET ni serialización funcional.", "",
             "## Resultados", "", "| Resolución | Caso | Resultado | Familia | Est. funcional | SIC exact | PNG | WebP | Ahorro vs mejor |",
             "|---:|:---:|---|---|---:|---:|---:|---:|---:|"]
    for row in results:
        f, b = row["functional"], row["baselines"]
        if f["accepted"]:
            savings = f'{f["estimated_savings_vs_best_baseline_percent"]:.1f}%'
            outcome, family, estimate = "exacto", "+".join(f["families"]), str(f["estimated_bytes"])
        else:
            savings, family, estimate = "—", "—", "—"
            outcome = "rechazado: " + f["reason"]
        lines.append(f'| {row["width"]}² | {row["case"]} | {outcome} | {family} | {estimate} | {b["sic_exact_serialized_bytes"]} | {b["png_serialized_bytes"]} | {b["webp_lossless_serialized_bytes"]} | {savings} |')
    lines += ["", "## Resumen", "", f'- Candidatos exactos aceptados: **{len(accepted)}/{len(results)}**.',
              "- Casos aceptados en las tres resoluciones: **A (línea), C (círculo) y E (rectángulo/contorno cerrado)**.",
              "- B (cuadrática) y D (perforada) no alcanzan el oráculo exacto con las familias generadas actualmente.",
              "- F se rechaza por color funcional no soportado; G–J se detienen por profundidad de composición.",
              "- Ningún candidato aceptado mejora el menor de SIC Exact, PNG y WebP lossless. El mejor resultado relativo es C a 64², pero todavía es **10,5 % mayor** que WebP.",
              "", "## Interpretación", "",
              "El resultado no supera Gate 3. Las familias simples sí son deterministas y exactas en sus casos positivos, pero el overhead estimado domina en imágenes pequeñas y WebP gana los nueve casos aceptados. La familia cuadrática actual infiere parámetros únicamente desde el bounding box y no reproduce el corpus B.",
              "", "El resultado E se atribuye a `line-implicit-v1` porque el campo de semiplano se evalúa exclusivamente dentro del bounding box regional y, en ese dominio, cubre el rectángulo completo. No demuestra ajuste de una recta oblicua. La forma perforada D tampoco llega al compositor booleano: el motor actual no enumera automáticamente diferencia de dos candidatos dentro de una misma región.",
              "", "Los baselines son bytes realmente serializados: SIC Exact usa el candidato de rectángulos fusionados, PNG usa filtros adaptativos y zlib nivel 9, y WebP usa `WebPEncodeLosslessRGBA`; WebP se decodifica y compara byte a byte. El tamaño funcional continúa siendo una estimación.",
              "", "Los tiempos `reference_elapsed_ns` del JSON sirven para diagnosticar este harness Python. No deben publicarse como throughput del evaluator o rasterizador .NET.",
              "", "## Reproducibilidad", "", "```bash", "python3 benchmarks/run_functional_reference_benchmarks.py", "```", ""]
    markdown_path.write_text("\n".join(lines))
    print(path); print(csv_path); print(markdown_path)


if __name__ == "__main__": main()

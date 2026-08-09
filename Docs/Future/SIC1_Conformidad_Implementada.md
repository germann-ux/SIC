# Conformidad de implementación SIC1

La implementación unificada resuelve las etapas E0–E8 como tres cortes verificables:

- **Tanda 1 (E0–E2):** contrato inmutable común de escena, fuentes tipadas, Q32.32, color lineal, DAG topológico y presupuestos normativos.
- **Tanda 2 (E3–E5):** contenedor `SIC1` con directorio alineado y CRC32C, round-trip estricto, `ValidatedArtifact`, composición source-over y geometría funcional serial real.
- **Tanda 3 (E6–E8):** recursos raster sin compresión, escenas híbridas, evaluación obligatoria serialize→parse→validate→render→compare y selección neutral por frontera/coste/hash.

## Resoluciones normativas

1. **Color:** se aprueba la tabla exhaustiva IEC sRGB8→linear Q0.16 (256 entradas) y su inversa exhaustiva linear Q0.16→sRGB8 (65 536 entradas), construidas una vez y consultadas durante rasterización. La cuantización usa ties-to-even.
2. **Ellipse SDF:** se fija una proyección Newton acotada a ocho iteraciones. La cantidad de iteraciones no depende de plataforma ni del error observado.
3. **SIC0:** no se incorpora import/export en SIC1: no hay corpus que justifique el coste. El lector heredado permanece aislado.
4. **Dispositivos:** v1 usa un perfil conservador único bajo los máximos normativos.
5. **RAST:** v1 se mantiene sin compresión.

El runtime SIC1 nunca acepta una escena contractual cruda: solo renderiza un `ValidatedArtifact`. SIC0 continúa disponible únicamente mediante sus APIs heredadas.

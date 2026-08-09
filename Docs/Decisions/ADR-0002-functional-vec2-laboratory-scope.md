# ADR-0002 — Alcance de Vec2 en la síntesis funcional de laboratorio

- **Estado:** Reemplazado por [ADR-0003](ADR-0003-unified-representation-architecture.md) (2026-08-09)
- **Fecha:** 2026-08-04
- **Alcance:** `SIC.Functional.*`
- **No modifica:** SIC Exact Core v0.1 ni ADR-0001

> Se conserva como registro del prototipo. Sus límites de laboratorio y su dependencia de ADR-0001 ya no
> gobiernan la arquitectura futura; las partes reutilizables deben satisfacer los contratos unificados.

## Contexto

La rasterización funcional ya dispone de evaluación `Vec2` y curvas paramétricas, pero la síntesis histórica solo producía máscaras escalares. El plan físico exige decidir si `Vec2` forma parte del MVP experimental o queda deshabilitado.

## Decisión

`Vec2` forma parte del MVP **exclusivamente dentro del laboratorio**. Una expresión `Vec2` solo puede terminar en `MakeVec2`, consumir entradas escalares y usarse con una aplicación `StrokeCurve`. El motor puede producir estos candidatos desde `SegmentSdfFamily` cuando `FunctionalSynthesisProfile.EnableParametricCurves` está habilitado.

Toda curva se compila antes de rasterizar, cuantiza sus constantes y grosor, usa subdivisiones enteras acotadas, evalúa `t=i/N` con extremos incluidos y contabiliza trabajo estático antes de asignar o recorrer píxeles.

No se asignan bytes, opcode estable, chunk `FUNC`, runtime serial ni opción CLI. ADR-0001 continúa bloqueando esas superficies.

## Consecuencias

- La comparación máscara/curva puede ejecutarse con la misma disciplina de calidad y costo `S/E/R/C/N`.
- Los perfiles de prueba pueden deshabilitar curvas mediante `EnableParametricCurves=false`.
- Cualquier interoperabilidad futura requiere una ADR sucesora y evidencia de bytes reales.

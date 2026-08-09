# ADR-0003 — Arquitectura unificada de representaciones SIC

- **Estado:** Aceptado
- **Fecha:** 2026-08-09
- **Reemplaza:** [ADR-0001](ADR-0001-functional-profile-disposition.md) y, en cuanto a alcance de laboratorio, [ADR-0002](ADR-0002-functional-vec2-laboratory-scope.md)
- **Contrato asociado:** [Arquitectura SIC futura](../Future/SIC_Arquitectura_Unificada.md)

## Contexto

ADR-0001 protegió un perfil implementado mientras no había evidencia para serializar el laboratorio funcional. Esa protección agotó su finalidad. No existen despliegues, consumidores externos ni promesas de compatibilidad. Mantener `SIC0` como centro inmutable obligaría a reducir funciones, máscaras, cónicas, curvas, color o alfa a instrucciones que no expresan su semántica, o a crear un segundo pipeline. Ambos resultados consolidarían deuda antes de la primera integración real.

El repositorio contiene activos Exact Core (contratos, formato, validador, runtime y renderer) y un prototipo funcional separado (DAG tipado, compilación, evaluación, raster, síntesis y medición), pero no un artefacto funcional real ni arbitraje común por bytes.

## Decisión

1. Se **retira** la congelación establecida por ADR-0001. Sus gates y el candidato `SIF0/FUNC/APPLY_FUNC` no son restricciones vigentes.
2. Exact Core pasa a ser una **familia de representación** reutilizable, denominada `ExactCore`, dentro del modelo común; `SIC0` v0.1 permanece documentado como formato heredado, no como ABI obligatorio.
3. Functional es una familia **de primera clase** del SIC futuro: comprende DAG matemático tipado, geometría, máscaras, color, alfa y extensiones declarativas acotadas. No es un reconocedor de círculos ni un adaptador hacia `FILL_CIRCLE`.
4. Tradicional, Functional e Hybrid comparten análisis de la imagen canónica, contrato de candidato, contenedor, validación, ejecución normativa, comparación y selección. Hybrid compone aplicaciones de varias familias en una lista única y ordenada.
5. Se autoriza cambiar contratos y formatos antes de que existan consumidores externos. Compatibilidad de lectura o escritura con `SIC0` solo se implementará si una etapa la justifica con costo y pruebas; no es automática.
6. Solo compiten candidatos **realmente serializables**. Tamaño significa longitud del artefacto emitido; fidelidad se mide renderizando tras parseo y validación; costo estático de validación y ejecución también participa.
7. Exactos y `bounded-lossy` son clases declaradas y verificables. Ninguna familia recibe preferencia. Functional amplía el espacio de búsqueda y puede perder frente a otra representación.
8. La integración se hará mediante cortes verticales sobre los contratos finales. Se prohíben formatos provisionales, adaptadores descartables, pipelines dobles y scaffolding vacío.

## Dirección de dependencias

Los contratos normativos no dependen de implementaciones. Formato materializa contratos; validación depende de contratos; ejecución acepta únicamente modelos validados; rasterización implementa la semántica normativa; análisis/generadores dependen de contratos y servicios de evaluación; selección solo consume evaluaciones y artefactos. Ningún generador llama directamente a detalles internos del renderer o del serializer para evadir esos límites.

## Consecuencias

### Positivas

- Una imagen puede mezclar recursos raster, instrucciones y expresiones sin traducciones semánticamente pobres.
- La interoperabilidad futura se decide una vez mediante el contenedor y ejecución comunes.
- El selector compara evidencia homogénea y auditable.

### Costes y riesgos

- Los contratos actuales de `SIC.Contracts` y `SIC.Functional.Contracts` deberán converger.
- El formato futuro no será un cambio compatible implícito de `SIC0`; requiere magic mayor nuevo (`SIC1`, decisión cerrada en la especificación).
- El prototipo funcional no es normativo y podrá cambiar para cumplir tipado, números y rasterización aquí definidos.

## Alternativas rechazadas

- **Functional desciende a Exact Core:** pierde funciones generales e híbridos reales.
- **Dos productos o perfiles ejecutados por separado:** duplica formato, validación, runtime y selección.
- **Chunk funcional ignorable en SIC0:** un lector antiguo produciría una imagen distinta.
- **Conservar compatibilidad por anticipado:** impone costo sin consumidor y congela accidentes del prototipo.

## Decisiones que no se reabren durante la implementación

Arquitectura única; `SIC1` como contenedor futuro; Exact Core como familia; DAG acíclico tipado y sin control de flujo; aplicaciones ordenadas como unidad de composición; validación completa antes de ejecutar; tamaño por bytes reales; fidelidad por raster normativo; y ausencia de preferencia de familia.

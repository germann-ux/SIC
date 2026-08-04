# SIC Functional — decisión Gate 5

**Fecha:** 2026-08-03  
**Decisión:** `mantener experimental`  
**Perfil serial autorizado:** no

## Resultado

La tanda 5 se cierra sin crear formato, runtime ni CLI funcional. La evidencia disponible es de laboratorio y utiliza estimaciones; no existen artefactos funcionales serializados cuyos bytes puedan compararse con SIC Exact Core, PNG y WebP lossless.

El cierre evita convertir una estimación en una promesa de interoperabilidad. SIC Exact Core v0.1 continúa siendo el único perfil normativo y operativo.

## Auditoría de gates

| Gate | Estado de cierre | Motivo |
|---:|---|---|
| 1 | no verificado independientemente | No se pudo ejecutar build/tests en el entorno de cierre. |
| 2 | no verificado independientemente | Hay familias sintéticas, pero falta evidencia ejecutada y versionada. |
| 3 | no superado | Solo existen bytes estimados y baselines suministrados por el llamador. |
| 4 | no superado | Faltan comparación Debug/Release, CI y mediciones de rendimiento versionadas. |
| 5 | cerrado | Decisión `mantener experimental`; no se autorizan bytes. |

## Evidencia que no debe interpretarse como Gate 3

El test de ahorro usa valores constantes para SIC/PNG/WebP. Sirve para probar el cálculo y el reporte, no para demostrar compresión. El corpus H–J también usa proxies generados; sirve para límites deterministas, no sustituye fotografía, ruido ni DAG binario adversarial versionados.

## Próximo punto de decisión

Las condiciones para reabrir están enumeradas en [ADR-0001](../../../Docs/Decisions/ADR-0001-functional-profile-disposition.md). Hasta cumplirlas, cualquier resultado debe etiquetarse como `EstimatedBytes` y ningún candidato funcional debe llegar al selector o la CLI estables.

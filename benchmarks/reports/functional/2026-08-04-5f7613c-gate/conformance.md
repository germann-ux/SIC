# SIC Functional — conformidad de laboratorio

- Commit: `5f7613c8290830c58c72da53dd0d6ddb4b1ed905`
- Perfil: `exact`
- WebP obligatorio: sí
- Artefactos RGBA funcionales producidos: 6
- Casos con valor potencial: 0
- Proxies ciegos ejecutados: 15
- Decisión: `maintain-experimental`

| Requisito | Evidencia ejecutada | Estado |
|---|---|---|
| Gramática cerrada y tipada; validación previa | Suites Debug/Release | implementado |
| Presupuestos de compilación y render | Tests de core/render y resultados del run | implementado |
| Verificación de candidatos cuantizados | Tests de síntesis | implementado |
| Hashes RGBA y formas canónicas deterministas | Tests golden y artefactos locales | implementado |
| Baselines SIC/PNG/WebP comparables | Benchmark nativo con WebP obligatorio | implementado |
| Rechazo explícito y sin ejecución arbitraria | Benchmark y tests de integración | implementado |
| Proxies negativos ciegos | 15 casos en corpus separado | implementado |
| Campos funcionales de color | n/a | no implementado; bloqueado por el gate |
| Serialización/runtime funcional real | n/a | no implementado; bloqueado por ADR-0001 |
| Integración con selector/CLI estable | n/a | no implementado; bloqueado por ADR-0001 |
| Corpus real con licencia | corpus actual sintético | pendiente antes de reabrir el gate serial |

Los archivos exactos de la ejecución —JSON, CSV, hashes completos, logs, TRX y artefactos— se regeneran localmente bajo `benchmarks/results/`.

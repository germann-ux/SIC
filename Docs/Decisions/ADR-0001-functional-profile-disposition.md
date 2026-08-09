# ADR-0001 — Disposición del perfil funcional experimental

- **Estado:** Reemplazado por [ADR-0003](ADR-0003-unified-representation-architecture.md) (2026-08-09)
- **Fecha:** 2026-08-03
- **Decisión Gate 5:** `mantener experimental`
- **Alcance:** SIC Functional, tandas 1–5
- **No modifica:** SIC Exact Core v0.1

> Esta decisión es histórica y ya no impone restricciones. En particular, la separación del laboratorio,
> el cierre de Gate 5, el congelamiento de `SIC0` y el diseño candidato `SIF0` fueron retirados por ADR-0003.

## Contexto

El plan funcional exige superar los Gates 1–4 antes de crear bytes, runtime o integración CLI. La rama contiene un laboratorio separado para contratos, semántica, rasterización, síntesis y benchmarking, pero no contiene evidencia ejecutada suficiente para afirmar que esos gates han sido superados:

1. el entorno de cierre no dispone del SDK `dotnet`, por lo que no se pudo compilar ni ejecutar la regresión completa;
2. el benchmark funcional todavía recibe los tamaños SIC/PNG/WebP de su llamador y solo produce `FunctionalEstimatedBytes`; no serializa un artefacto funcional;
3. el control del 10 % usa tamaños sintéticos en un test unitario, no artefactos completos generados por encoders versionados;
4. los casos de fotografía y DAG adversarial son proxies sintéticos, no un corpus de entradas y artefactos versionados;
5. no existen resultados comparativos Debug/Release ni evidencia de throughput y memoria en los entornos CI soportados.

Por tanto, implementar ahora `SIC.Functional.Format`, `SIC.Functional.Validation`, `SIC.Functional.Runtime`, un chunk `FUNC` o una opción CLI violaría los gates explícitos del plan.

## Decisión

SIC Functional se **mantiene como laboratorio experimental sin perfil serial**. No se crean los proyectos del paso 5B ni el adaptador/CLI del paso 5C. Ningún proyecto estable puede depender de `SIC.Functional.*`, y los bytes de SIC Exact Core v0.1 permanecen congelados.

Esta decisión no significa que el experimento sea inválido. Significa que su evidencia actual permite continuar investigación interna, pero no sustenta interoperabilidad, una promesa de compatibilidad ni afirmaciones de ahorro basadas en bytes reales.

## Decisiones de diseño serial cerradas

Las siguientes reglas evitan ambigüedad si una ADR posterior propone reabrir la serialización. Son condiciones necesarias, no una autorización para implementar el formato.

### Identidad y negociación

- Un perfil funcional futuro **no** reutilizará magic `SIC0`, versión 0.1, flags reservados ni un chunk ancillary dentro de Exact Core.
- Deberá obtener una identidad de perfil distinta; el identificador candidato para revisión es `SIF0`, versión de perfil 0.1.
- La identidad candidata no queda reservada ni normativa hasta que otra ADR cambie esta decisión a `integrar` o `reducir`.
- Un consumidor Exact Core debe rechazarla por magic antes de interpretar chunks. No habrá autodetección heurística.

### Recurso `FUNC`, cardinalidad y orden

- El perfil candidato tendría exactamente un chunk crítico `FUNC`, después de recursos compartidos y antes de `CODE`.
- Ausencia, duplicación o aparición posterior a `CODE` sería un error fatal.
- `FUNC` no podrá aparecer en un archivo `SIC0`; un `FUNC` ancillary sería insuficiente porque consumidores antiguos podrían ignorarlo y renderizar un resultado distinto.
- Cada chunk conservaría cabecera, longitud, flags y CRC32 con la misma disciplina de integridad de Exact Core, pero bajo la identidad nueva.

### Layout candidato

Todos los enteros y `float32` serían little-endian. No se permitiría padding implícito.

Cabecera de `FUNC`:

| Campo | Tipo | Regla |
|---|---:|---|
| resource version | `u16` | `1` |
| expression count | `u16` | `1..256` |
| total node count | `u32` | `1..4096` |
| total parameter count | `u32` | `0..1024` |

Cada expresión se ordenaría por `expressionId` ascendente y tendría esta cabecera:

| Campo | Tipo |
|---|---:|
| expression id | `u16` |
| node count | `u16` |
| parameter count | `u16` |
| root node | `u16` |
| bounds x/y | `i32`, `i32` |
| bounds width/height | `u32`, `u32` |
| output type | `u8` |
| reserved | 3 bytes, cero |

Después se escribirían parámetros `float32` y nodos de 24 bytes. Cada nodo contendría `opcode:u8`, `outputType:u8`, `arity:u8`, `flags:u8=0`, `immediate:f32`, siete índices `u16` y dos bytes reservados a cero. Los inputs no usados serían `0xffff`. Los parámetros y constantes normalizarían `-0` a `+0`; NaN e infinitos quedarían prohibidos.

El `CODE` del perfil candidato tendría una instrucción `APPLY_FUNC` de 16 bytes: `expressionId:u16`, modo y cobertura `u8`, RGBA8, `strokeWidth:f32`, fill rule y tres bytes reservados. Su orden en `CODE` sería el orden alfa. Esta gramática pertenecería únicamente al perfil nuevo; no se asigna un opcode de Exact Core.

### Referencias, canonicalización y chunks

- IDs de expresión únicos y referencias solo a recursos anteriores.
- Inputs de nodo estrictamente menores que el índice consumidor; se rechazan ciclos, referencias futuras e índices fuera de rango.
- Orden canónico: expresiones por ID, parámetros en orden contractual y DAG topológico canónico; campos reservados siempre cero.
- `PLTE`, `SYMB` y `PATT` no parametrizarían expresiones en la primera versión. `APPLY_FUNC` usaría RGBA8 directo.
- Chunks críticos desconocidos se rechazarían. Chunks no críticos podrían ignorarse únicamente si no alteran el raster normativo.

### Límites normativos y operativos candidatos

Los máximos normativos candidatos serían: 256 expresiones, 4096 nodos totales, 1024 parámetros, profundidad 64, 4096 aplicaciones, 4096 subdivisiones por curva y 100 000 000 unidades estáticas de render. El validador comprobaría la cota antes de asignar buffers o rasterizar. Una implementación podría usar límites operativos menores si los anuncia y rechaza limpiamente; nunca mayores que los normativos.

### Semántica de aplicación candidata

- Bounds se intersectarían con canvas y clip; no afirmarían soporte matemático.
- Máscaras usarían comparación SDF inclusiva `<= 0`.
- Antialiasing fijo usaría cuatro offsets `(1/4,1/4)`, `(3/4,1/4)`, `(1/4,3/4)`, `(3/4,3/4)` y convertiría cobertura a alfa antes de `source-over`.
- Curvas evaluarían `t=i/N`, incluyendo ambos extremos, con `N` serializado y acotado.
- Color, modo, grosor, fill rule y orden alfa formarían parte de `APPLY_FUNC`; no existiría estado lateral.

## Condiciones para reabrir

Una ADR sucesora solo podrá autorizar el paso 5B cuando exista evidencia versionada de:

1. `dotnet build` y suite completa Exact Core/Functional en Debug y Release;
2. golden RGBA8, fuzz y prueba conservadora de trabajo estático;
3. corpus A–J con entradas reales, hashes y controles negativos;
4. baselines SIC, PNG y WebP realmente serializados y reproducibles;
5. al menos un artefacto funcional completo que cumpla Gate 3 con bytes reales;
6. umbrales de rendimiento fijados antes de medir y resultados en CI;
7. revisión explícita de seguridad y del layout candidato anterior.

## Consecuencias

### Positivas

- Exact Core conserva formato, loader, runtime, CLI y selector sin cambios.
- No se presentan estimaciones como bytes serializados.
- El laboratorio puede refinar semántica y corpus sin crear deuda de compatibilidad.

### Negativas

- No hay `.sic` funcional, round-trip binario, CLI ni selección automática.
- Gate 5 queda cerrado como `mantener experimental`, no como `integrar`.

## Alternativas rechazadas

- **Añadir `FUNC` a `SIC0` como chunk crítico:** cambia de hecho el perfil congelado y rompe consumidores 0.1.
- **Añadir `FUNC` como ancillary:** permite que consumidores antiguos lo ignoren y produzcan un raster semánticamente distinto.
- **Implementar un formato “provisional”:** generaría fixtures y dependencias sobre un layout no respaldado por gates.
- **Declarar abandono:** la separación arquitectónica conserva valor experimental y todavía no existe evidencia negativa suficiente para cancelar toda investigación.

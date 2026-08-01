# SIC

Repositorio de trabajo para SIC (Sucesión Image Codec).

## Estructura inicial

- `Docs/`: documentación v0.1 y futuras versiones.
- `src/`: capas de implementación.
- `tests/`: pruebas por capa.

## Estado

La implementación incluye un pipeline funcional para cargar, validar y renderizar el perfil mínimo documentado. Actualmente soporta:

- primitivas `CLEAR`, `FILL_RECT`, `FILL_ROUND_RECT`, `FILL_CIRCLE`, `FILL_POLYGON` y `FILL_LINEAR_GRADIENT`;
- estado gráfico mediante `PUSH_STATE` y `POP_STATE`;
- transformaciones `TRANSLATE` y `SCALE`;
- clipping rectangular mediante `SET_CLIP_RECT`;
- símbolos reutilizables mediante chunks `SYMB` y `DRAW_SYMBOL`;
- composición alfa `source-over` y exportación raster a PPM.

El compilador PNG → SIC, el selector de formato y las instrucciones fuera del perfil mínimo siguen reservados para etapas posteriores.

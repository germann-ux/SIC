# SIC.Compiler

Compilador exacto y acotado de raster canónico RGBA8 a SIC. `SicRasterCompiler` ejecuta passes de síntesis observables; `SicPngCompiler` es un frontend compatible que decodifica PNG no entrelazado de 8 bits en gris, RGB o RGBA.

La síntesis genera varios candidatos —rectángulos fusionados verticalmente sobre un fondo dominante, gradiente lineal exacto y patrón periódico—, renderiza cada uno para comprobar igualdad RGBA y selecciona el menor tamaño serializado. Los reportes incluyen aplicabilidad, estimación opcional, tamaño real, tiempo, verificación y descarte. Puede rechazar SIC cuando el mejor candidato no reduce la fuente.

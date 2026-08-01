# SIC.Compiler

Compilador exacto y acotado de PNG a SIC. El decoder inicial admite PNG no entrelazado de 8 bits en gris, RGB o RGBA.

La síntesis genera varios candidatos —rectángulos fusionados verticalmente sobre un fondo dominante, gradiente lineal exacto y símbolo periódico—, renderiza cada uno para comprobar igualdad RGBA y selecciona el menor tamaño serializado. Puede rechazar SIC cuando el mejor candidato no reduce el PNG fuente.

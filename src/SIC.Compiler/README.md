# SIC.Compiler

Compilador exacto y acotado de PNG a SIC. El decoder inicial admite PNG no entrelazado de 8 bits en gris, RGB o RGBA. La síntesis usa runs horizontales de color como `FILL_RECT`, verifica los límites de instrucciones y puede rechazar la salida cuando no reduce el tamaño del PNG fuente.

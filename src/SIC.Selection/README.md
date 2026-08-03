# SIC.Selection

Selector determinista SIC/PNG/WebP en dos fases. `SicRasterPreselector` mide repetición, variación local y diversidad de color sin compilar y decide si vale la pena intentar SIC. `SicFormatArbiter` toma la decisión final comparando el tamaño real del mejor SIC exacto contra PNG y, cuando se proporciona, WebP lossless.

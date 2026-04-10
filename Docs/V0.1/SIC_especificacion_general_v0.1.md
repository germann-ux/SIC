# SIC — Especificación General v0.1

**Estado:** Borrador fundacional  
**Nombre oficial del proyecto:** SIC — *Sucesión Image Codec*  
**Versión del documento:** 0.1  
**Idioma base:** Español  

---

## 1. Propósito del documento

Este documento establece la especificación general inicial del proyecto **SIC (Sucesión Image Codec)**. Su función es definir con claridad la naturaleza del sistema, el problema que busca resolver, su filosofía de diseño, su alcance, sus componentes principales y la terminología oficial que servirá como base para documentos posteriores.

La intención de esta especificación no es describir todavía el formato binario final ni el conjunto detallado de instrucciones, sino fijar el **marco conceptual y técnico general** sobre el cual se construirá el resto del proyecto.

Este documento debe ser tratado como el punto de partida formal de SIC.

---

## 2. Identidad del proyecto

**SIC** es un sistema de representación visual basado en instrucciones, diseñado para describir imágenes mediante una sucesión finita de operaciones gráficas en lugar de almacenarlas exclusivamente como una matriz explícita de píxeles.

En términos generales, SIC propone un cambio de enfoque: una imagen deja de entenderse únicamente como un bloque de datos rasterizados y pasa a interpretarse como un **resultado visual reconstruible** a partir de una descripción estructurada.

La idea central del proyecto es que, para ciertos tipos de imágenes, la representación por instrucciones puede ser considerablemente más compacta, flexible y reutilizable que el almacenamiento explícito de cada píxel.

---

## 3. Problema que SIC busca resolver

Los formatos de imagen tradicionales almacenan o transmiten información visual principalmente como datos explícitos o como transformaciones estadísticas de esos datos. Aunque estos enfoques son altamente eficaces para una gran variedad de casos, no siempre aprovechan de forma óptima la **estructura interna** de imágenes con las siguientes características:

- geometría clara,
- repetición,
- simetría,
- gradientes simples,
- composición modular,
- generación procedural controlada.

En contextos como interfaces, sprites estilizados, íconos, paneles de videojuego, tiles o texturas generables, una imagen puede describirse de forma más natural como una serie de decisiones gráficas que como una lista extensa de valores de color.

SIC nace para abordar ese caso específico: **representar imágenes estructuradas mediante instrucciones compactas y deterministas**.

---

## 4. Tesis central de SIC

La tesis conceptual de SIC puede expresarse así:

> Una imagen no siempre necesita almacenarse como un conjunto explícito de píxeles; en muchos casos puede representarse como una sucesión finita de instrucciones que, al ejecutarse, reconstruyen su contenido visual.

Bajo este modelo, el valor del sistema no depende de eliminar la información, sino de **reorganizarla en una forma más expresiva y eficiente** cuando la estructura visual de la imagen lo permite.

SIC no niega el modelo raster; lo desplaza a una fase posterior. La imagen final sigue pudiendo rasterizarse, mostrarse, exportarse o integrarse en sistemas gráficos convencionales. Lo que cambia es la forma en que se describe y conserva.

---

## 5. Objetivos generales

Los objetivos principales de SIC son los siguientes:

### 5.1 Objetivo principal

Definir un sistema de representación visual capaz de describir imágenes 2D mediante instrucciones finitas, deterministas y serializables, con énfasis en la eficiencia estructural.

### 5.2 Objetivos específicos

1. Reducir el tamaño de representación de imágenes con alta estructura geométrica, repetitiva o procedural simple.
2. Permitir la reconstrucción determinista de una imagen a partir de una secuencia de instrucciones.
3. Proporcionar una base formal para un formato de archivo propio (`.sic`).
4. Establecer una máquina de ejecución o renderizado claramente definida.
5. Habilitar un compilador capaz de convertir imágenes tradicionales hacia representación SIC cuando resulte conveniente.
6. Facilitar estrategias híbridas donde SIC solo se use en los casos en que realmente aporta ventaja.

---

## 6. Filosofía de diseño

SIC se rige por una filosofía técnica clara:

### 6.1 Compresión por representación

SIC no se concibe primero como un compresor estadístico, sino como un sistema de **representación estructural**. La compresión surge como consecuencia de describir bien una imagen, no únicamente de aplicar técnicas estadísticas sobre datos rasterizados.

### 6.2 Declaratividad

SIC debe describir **qué** se dibuja y **cómo se compone visualmente**, evitando en lo posible convertir el formato en un lenguaje de programación general. Su núcleo debe ser declarativo y acotado.

### 6.3 Determinismo

Toda ejecución válida de un archivo SIC debe producir el mismo resultado visual bajo las mismas reglas de interpretación. La reproducibilidad es obligatoria.

### 6.4 Acotamiento

El sistema no debe depender de código arbitrario ni permitir una complejidad descontrolada. Su expresividad debe ser suficiente para representar imágenes estructuradas, pero sin sacrificar seguridad, previsibilidad y legibilidad técnica.

### 6.5 Honestidad técnica

SIC no pretende reemplazar universalmente a PNG, JPEG, WebP o formatos similares. Su diseño reconoce desde el inicio que existen dominios donde no será el formato natural ni la opción más eficiente.

---

## 7. Alcance del sistema

### 7.1 Dentro del alcance

SIC está pensado principalmente para imágenes y recursos visuales donde predominen una o varias de las siguientes propiedades:

- formas geométricas claras,
- colores planos o semiplanos,
- bordes definidos,
- componentes reutilizables,
- patrones repetitivos,
- gradientes controlados,
- estructuras simétricas,
- elementos paramétricos,
- texturas procedurales simples o controladas,
- assets 2D para videojuegos,
- elementos de interfaz,
- iconografía,
- recursos de bajo peso con alto potencial de reconstrucción.

### 7.2 Fuera del alcance natural

SIC no tiene como caso natural de éxito:

- fotografía detallada,
- ruido visual de alta entropía,
- ilustración extremadamente compleja,
- pintura digital orgánica con microvariación intensa,
- contenido cuyo valor visual dependa de detalle impredecible píxel a píxel.

Esto no significa que dichos contenidos no puedan expresarse en SIC, sino que hacerlo puede no aportar ventaja práctica en tamaño, complejidad o rendimiento.

---

## 8. Supuesto de funcionamiento

SIC parte de la siguiente hipótesis operativa:

> Si la complejidad descriptiva de una imagen es considerablemente menor que el costo de almacenar su contenido explícito, entonces una representación por instrucciones puede resultar más eficiente que una representación raster convencional.

Dicho de otra manera, SIC gana cuando una imagen puede explicarse con pocas reglas.

Por ello, SIC es especialmente adecuado en escenarios donde la imagen puede modelarse como una combinación de:

- primitivas geométricas,
- regiones uniformes,
- gradientes,
- repeticiones,
- transformaciones,
- símbolos reutilizables,
- componentes procedurales de baja complejidad.

---

## 9. Modelo conceptual general

En SIC, una imagen se entiende como el resultado de ejecutar una sucesión finita de instrucciones sobre un lienzo bidimensional.

Conceptualmente, el modelo puede expresarse así:

```text
Canvas + Estado gráfico + Secuencia de instrucciones -> Imagen rasterizada
```

O bien, en forma resumida:

```text
Imagen = Ejecutar(Programa_SIC, Canvas)
```

En este contexto, la imagen deja de ser tratada como un simple bloque de datos estáticos y pasa a ser entendida como una **salida visual reconstruible**.

---

## 10. Componentes principales del ecosistema SIC

El proyecto SIC no se limita a un archivo. Su arquitectura conceptual está compuesta, al menos, por los siguientes elementos.

### 10.1 Formato `.sic`

Es el contenedor serializado que almacena la representación de una imagen en términos de instrucciones, metadatos y estructuras auxiliares.

### 10.2 ISA de SIC

Es el conjunto de instrucciones oficiales del sistema. Define qué operaciones gráficas son válidas, cómo se interpretan y cuáles son sus parámetros.

### 10.3 Máquina de ejecución o renderizado

Es el componente responsable de leer un archivo SIC, interpretar sus instrucciones y producir una salida visual rasterizada o equivalente.

### 10.4 Compilador o convertidor

Es el sistema encargado de transformar imágenes de entrada, por ejemplo PNG, hacia representación SIC cuando la estructura detectada lo justifique.

### 10.5 Sistema de selección o decisión

Es el mecanismo encargado de determinar si una imagen conviene o no convertirla a SIC. Esto permite integrar SIC en pipelines híbridos junto con otros formatos.

### 10.6 Herramientas auxiliares

Incluyen validadores, visores, serializadores, editores, benchmarks y utilidades de inspección.

---

## 11. Naturaleza del archivo SIC

Un archivo SIC debe ser entendido como una **descripción visual ejecutable en sentido acotado**, no como un ejecutable general.

Esto implica que:

- contiene instrucciones interpretables,
- produce un resultado visual,
- puede optimizarse,
- puede serializarse de forma compacta,
- pero no debe permitir ejecución arbitraria ni semántica abierta comparable a un lenguaje de propósito general.

En términos conceptuales, SIC está más cerca de un **bytecode gráfico declarativo** que de un programa libre.

---

## 12. Compatibilidad conceptual con imágenes tradicionales

SIC no exige abandonar el ecosistema actual de imágenes. Puede coexistir con formatos existentes de varias maneras:

1. como formato nativo para ciertos assets,
2. como formato intermedio de compilación,
3. como representación optimizada dentro de motores o pipelines,
4. como origen de rasterización hacia PNG, WebP u otros formatos cuando sea necesario.

En consecuencia, SIC debe pensarse como un sistema **complementario y especializado**, no necesariamente excluyente.

---

## 13. Principio de uso inteligente

Uno de los principios rectores del proyecto es el siguiente:

> SIC debe utilizarse donde su modelo estructural aporte una ventaja real.

Esto implica rechazar la idea de que todo contenido visual deba forzarse al formato. Un sistema maduro basado en SIC debería ser capaz de convivir con otros formatos y usarse selectivamente.

Por ello, el proyecto asume desde su base la validez de estrategias híbridas.

---

## 14. Limitaciones reconocidas desde el origen

SIC reconoce explícitamente los siguientes límites fundacionales:

1. No toda imagen posee estructura suficiente para beneficiarse del modelo.
2. Una representación más compacta puede requerir mayor costo de reconstrucción en tiempo de ejecución.
3. La calidad del sistema depende fuertemente del diseño de su ISA y de su compilador.
4. Un exceso de expresividad puede volver el formato difícil de validar, optimizar y asegurar.
5. La eficiencia de SIC no se mide solo por peso, sino también por tiempo de render, costo computacional y fidelidad al objetivo visual.

Estas limitaciones no invalidan el proyecto; lo ubican correctamente dentro de la ingeniería real.

---

## 15. Principios no negociables

Los siguientes principios deben preservarse durante la evolución del proyecto:

### 15.1 Determinismo
Toda instrucción válida debe producir resultados previsibles y consistentes.

### 15.2 Serialización clara
El formato debe ser formalizable, versionable y verificable.

### 15.3 Seguridad
No debe permitirse ejecución arbitraria ni comportamientos ambiguos.

### 15.4 Modularidad
Los componentes del sistema deben documentarse y evolucionar de forma separable.

### 15.5 Especialización honesta
SIC debe optimizar donde tenga sentido, sin pretender resolver de forma superior todos los casos visuales posibles.

---

## 16. Terminología oficial inicial

A efectos de los documentos del proyecto, se adoptan las siguientes definiciones preliminares:

### 16.1 SIC
Sigla oficial de **Sucesión Image Codec**.

### 16.2 Programa SIC
Secuencia finita de instrucciones válidas que describe una imagen o recurso visual.

### 16.3 Instrucción SIC
Unidad mínima de operación visual reconocida por la máquina de ejecución.

### 16.4 Canvas
Superficie bidimensional sobre la cual se ejecutan las instrucciones.

### 16.5 Estado gráfico
Conjunto de parámetros activos durante la ejecución, por ejemplo transformación, recorte, color global o similares, según la versión.

### 16.6 Rasterización
Proceso mediante el cual la descripción SIC se convierte en una representación explícita de píxeles visible o exportable.

### 16.7 Compilación a SIC
Proceso de transformar una representación visual de entrada en un programa SIC equivalente o aproximado.

### 16.8 Imagen estructurada
Imagen cuya organización visual puede describirse de forma compacta mediante reglas, patrones, geometría o procedimientos simples.

### 16.9 Imagen de alta entropía
Imagen con variación local elevada, baja regularidad descriptiva y poca capacidad de simplificación estructural.

### 16.10 Perfil SIC
Subconjunto definido del sistema, pensado para una etapa, implementación o caso de uso particular.

---

## 17. Relación con documentos posteriores

Esta especificación general funciona como documento raíz. A partir de ella deberán derivarse, al menos, los siguientes documentos especializados:

1. **Modelo Matemático y Teórico de SIC**
2. **Especificación del Formato `.sic`**
3. **Conjunto de Instrucciones (ISA) de SIC**
4. **Máquina de Renderizado de SIC**
5. **Especificación del Compilador PNG → SIC**
6. **Métricas y Benchmarking de SIC**
7. **Modelo de Seguridad de SIC**
8. **Perfil Mínimo Implementable de SIC**

Cada uno de esos documentos deberá ser coherente con los principios establecidos aquí.

---

## 18. Estado actual del proyecto

En su estado actual, SIC debe entenderse como una propuesta formal en fase temprana de definición. Su prioridad inmediata no es cubrir todos los casos posibles, sino construir una base sólida, consistente y extendible.

La primera meta práctica del proyecto debe ser la definición de un **perfil mínimo viable**, acompañado de:

- una especificación clara,
- un conjunto de instrucciones reducido,
- un renderer básico,
- y pruebas sobre assets estructurados.

---

## 19. Conclusión general

SIC propone una reinterpretación del problema de representación de imágenes. En lugar de asumir que toda imagen debe almacenarse como una colección explícita de píxeles, plantea que en muchos casos el contenido visual puede conservarse de forma más inteligente como una sucesión finita de instrucciones.

Su valor no reside en prometer superioridad universal, sino en introducir una alternativa especializada, estructural y potencialmente muy eficiente para dominios visuales concretos.

En consecuencia, SIC debe desarrollarse como un sistema técnico serio, con límites claros, documentación rigurosa y una evolución controlada. Su fortaleza no depende de exagerar su alcance, sino de funcionar con precisión allí donde su modelo resulta naturalmente ventajoso.

---

## 20. Resumen ejecutivo

SIC es un códec o sistema de representación visual basado en instrucciones. Su propósito es describir imágenes mediante una sucesión finita de operaciones gráficas ejecutables sobre un lienzo, en lugar de depender exclusivamente del almacenamiento explícito de píxeles.

Está pensado especialmente para imágenes estructuradas, como assets 2D, interfaces, iconografía, patrones y contenido procedural simple. No busca reemplazar universalmente a los formatos raster tradicionales, sino complementarlos de manera inteligente donde la representación estructural aporta ventaja real.

Esta especificación general fija el marco conceptual del proyecto y sienta la base para documentos técnicos posteriores dedicados al formato, la ISA, la máquina de ejecución, el compilador y las métricas.

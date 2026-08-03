# SIC — Sistema de Síntesis y Composición Funcional v0.1



**Estado:** Borrador técnico experimental

**Nombre oficial del proyecto:** SIC — *Sucesión Image Codec*

**Documento:** Sistema de Síntesis y Composición Funcional

**Versión del documento:** 0.1

**Clasificación:** Extensión experimental del compilador y perfil funcional derivado

**Idioma base:** Español



---



## 1. Propósito del documento



Este documento define el **Sistema de Síntesis y Composición Funcional de SIC v0.1**, una extensión experimental orientada a representar determinadas estructuras visuales mediante funciones matemáticas parametrizadas y composiciones funcionales cerradas.



El sistema tiene dos responsabilidades principales:



1. definir un **Componedor Funcional** capaz de analizar regiones, contornos, máscaras y campos de color extraídos de una imagen raster;

2. definir un **Perfil Funcional Experimental de SIC** capaz de representar y ejecutar las funciones obtenidas sin introducir código arbitrario, ambigüedad semántica ni complejidad no acotada.



La finalidad de esta extensión no es sustituir las primitivas geométricas ya existentes, sino añadir una nueva familia de representaciones candidatas al compilador.



Una región podrá seguir representándose mediante:



* rectángulos;

* círculos;

* elipses;

* polígonos;

* gradientes;

* símbolos;

* patrones;

* o, cuando resulte conveniente, mediante una función o composición funcional.



El sistema deberá seleccionar la representación que produzca el mejor equilibrio entre:



* tamaño serializado;

* fidelidad visual;

* costo de compilación;

* costo de renderizado;

* complejidad estructural;

* y estabilidad numérica.



---



## 2. Naturaleza de la propuesta



La extensión funcional parte de una observación central:



> Muchas estructuras visuales no solo pueden describirse como formas geométricas aisladas, sino como el resultado de una ley matemática evaluada sobre un dominio espacial.



Una curva puede expresarse mediante una función paramétrica.



Una región puede definirse mediante una desigualdad implícita.



Una textura o gradiente puede describirse mediante un campo escalar o de color.



Una figura compleja puede obtenerse mediante la composición de varias funciones simples.



Por tanto, el sistema propone ampliar la noción de candidato estructural del compilador:



```text

Candidato estructural =

    primitiva geométrica

    | símbolo

    | patrón

    | gradiente

    | función parametrizada

    | composición funcional

```



La función no debe elegirse por su elegancia matemática ni por el simple hecho de existir. Debe competir bajo el mismo modelo de costo que cualquier otra representación SIC.



---



## 3. Relación con el sistema SIC existente



El Sistema de Síntesis y Composición Funcional no redefine la identidad fundamental de SIC.



SIC continúa siendo:



* declarativo;

* determinista;

* finito;

* serializable;

* acotado;

* especializado;

* y selectivo.



La extensión funcional debe respetar las siguientes decisiones existentes:



1. el compilador analiza la imagen y genera candidatos estructurales;

2. la representación final debe materializarse primero como un programa SIC canónico;

3. el renderer ejecuta semántica ya validada y no descubre estructura;

4. el sistema puede rechazar una representación funcional si no resulta conveniente;

5. el lenguaje no puede admitir expresiones arbitrarias;

6. toda ejecución debe estar protegida por límites operativos.



El perfil funcional no forma parte obligatoria del Perfil Mínimo Implementable de SIC v0.1. Debe considerarse inicialmente un perfil derivado y experimental.



---



## 4. Tesis central



La tesis del sistema puede expresarse de la siguiente manera:



> Si una región visual puede aproximarse mediante una función o composición funcional cuyo costo total sea menor que el de las primitivas geométricas, polígonos o datos raster necesarios para reproducirla, entonces dicha función constituye una representación SIC candidata válida.



Sea (R) una región de la imagen y sea (f) una descripción funcional candidata. La función será útil cuando:



[

S(f)+O(f)<S(A_R)

]



donde:



* (S(f)) es el costo serializado de la función y sus parámetros;

* (O(f)) es el sobrecosto de identificación, dominio y operación de render;

* (A_R) es una representación alternativa de la misma región.



Sin embargo, el tamaño no es suficiente. También deben considerarse error y ejecución:



[

J(f)=

\lambda_s S(f)

+

\lambda_e \varepsilon(R,\hat{R}*f)

+

\lambda_r C*{\mathrm{render}}(f)

+

\lambda_c C_{\mathrm{estructura}}(f)

+

\lambda_n C_{\mathrm{numérico}}(f)

]



donde:



* (S(f)) representa el costo serial;

* (\varepsilon(R,\hat{R}_f)) representa el error de reconstrucción;

* (C_{\mathrm{render}}(f)) representa el costo esperado de evaluación y rasterización;

* (C_{\mathrm{estructura}}(f)) penaliza expresiones innecesariamente complejas;

* (C_{\mathrm{numérico}}(f)) penaliza inestabilidad, discontinuidades o dominios problemáticos;

* y los coeficientes (\lambda) son definidos por el perfil activo.



La función seleccionada no tiene que ser matemáticamente mínima. Debe ser suficientemente compacta, fiel, estable y rápida.



---



## 5. Objetivos generales



El sistema debe cumplir los siguientes objetivos:



1. detectar regiones visuales susceptibles de representación funcional;

2. ajustar parámetros de familias funcionales conocidas;

3. componer funciones simples cuando una sola familia resulte insuficiente;

4. comparar las soluciones funcionales contra primitivas SIC convencionales;

5. emitir únicamente expresiones pertenecientes a una gramática cerrada;

6. garantizar evaluación determinista;

7. limitar estrictamente el costo de compilación y ejecución;

8. conservar la capacidad de rechazo;

9. producir reportes explicables sobre las decisiones tomadas;

10. habilitar nuevas formas de compresión estructural sin convertir SIC en un lenguaje general.



---



## 6. Alcance inicial



La versión experimental v0.1 debe concentrarse en estructuras visuales como:



* curvas suaves;

* bordes periódicos;

* ondas;

* arcos;

* contornos paramétricos;

* formas cerradas simples;

* combinaciones booleanas de formas;

* campos radiales;

* sombras matemáticamente regulares;

* gradientes no cubiertos por las instrucciones actuales;

* patrones continuos;

* máscaras definibles mediante campos escalares;

* texturas procedurales de baja complejidad.



No es objetivo inicial resolver:



* fotografía;

* pintura orgánica de alta frecuencia;

* síntesis simbólica matemática irrestricta;

* descubrimiento de cualquier función imaginable;

* ejecución de código proporcionado por el usuario;

* shaders arbitrarios;

* redes neuronales embebidas;

* sistemas iterativos no acotados;

* fractales de profundidad libre;

* ecuaciones diferenciales evaluadas en runtime;

* ni expresiones dependientes de recursos externos.



---



## 7. Distinción entre compilación y ejecución



El diseño debe separar claramente dos niveles.



### 7.1 Nivel de compilación



El compilador puede realizar operaciones costosas como:



* extraer contornos;

* ajustar parámetros;

* ejecutar optimización numérica;

* probar múltiples familias funcionales;

* componer expresiones;

* podar términos;

* renderizar candidatos;

* medir error;

* comparar costos.



El compilador puede explorar miles de hipótesis siempre que respete sus límites operativos.



### 7.2 Nivel de ejecución



El archivo SIC final debe contener únicamente:



* una expresión pequeña;

* operadores permitidos;

* parámetros finitos;

* un dominio explícito;

* límites de evaluación definidos;

* y una operación gráfica concreta.



El renderer no debe optimizar, descubrir, resolver ni interpretar matemáticas abiertas. Solo debe evaluar una representación funcional previamente validada.



El principio arquitectónico es:



> La inteligencia de descubrimiento pertenece al compilador; la simplicidad de ejecución pertenece al runtime.



---



## 8. Terminología oficial



### 8.1 Componedor Funcional



Subsistema del compilador encargado de construir expresiones funcionales a partir de candidatos simples.



### 8.2 Síntesis funcional



Proceso mediante el cual se selecciona la estructura de una función, sus operadores y sus parámetros.



### 8.3 Ajuste paramétrico



Proceso mediante el cual se estiman los parámetros de una estructura funcional previamente seleccionada.



### 8.4 Familia funcional



Plantilla matemática cerrada cuyos parámetros pueden ajustarse.



Ejemplos:



[

f(x)=ax+b

]



[

f(x)=a\sin(bx+c)+d

]



### 8.5 Expresión funcional



Árbol o grafo acíclico compuesto por nodos permitidos por el perfil.



### 8.6 Campo escalar



Función que asigna un valor escalar a cada punto del dominio:



[

F:D\rightarrow\mathbb{R}

]



### 8.7 Campo de color



Función que asigna un color a cada punto:



[

C:D\rightarrow RGBA

]



### 8.8 Curva paramétrica



Par de funciones evaluadas sobre un parámetro común:



[

\gamma(t)=\big(x(t),y(t)\big)

]



### 8.9 Función implícita



Campo escalar que define una frontera o región mediante una condición:



[

F(x,y)=0

]



o:



[

F(x,y)\leq 0

]



### 8.10 Función de distancia con signo



Campo escalar que aproxima la distancia de un punto a una frontera y distingue interior y exterior por su signo.



### 8.11 Residuo visual



Diferencia entre la región original y la región producida por un candidato funcional.



### 8.12 Presupuesto funcional



Conjunto de límites máximos aplicables a una expresión, su búsqueda y su ejecución.



---



## 9. Modelo formal general



Sea una imagen raster:



[

I:D\rightarrow C

]



y una región:



[

R\subseteq D

]



El sistema busca una descripción funcional (f) perteneciente al lenguaje funcional cerrado (L_F).



La función puede producir:



1. una curva;

2. una máscara;

3. un valor escalar;

4. un color;

5. una distancia;

6. o una combinación de estas salidas.



La reconstrucción local producida por (f) se denota:



[

\hat{I}_f:R\rightarrow C

]



El problema de síntesis consiste en aproximar:



[

f^*=

\arg\min_{f\in L_F}

J(f)

]



sujeto a:



[

\varepsilon(I|_R,\hat{I}_f)\leq \tau_e

]



[

S(f)\leq \tau_s

]



[

C_{\mathrm{render}}(f)\leq \tau_r

]



[

C_{\mathrm{estructura}}(f)\leq \tau_c

]



donde los valores (\tau) son límites del perfil.



En la práctica, el compilador no debe intentar resolver el mínimo global exacto. Debe usar una búsqueda heurística progresiva y acotada.



---



## 10. Tipos de representación funcional



El perfil funcional debe distinguir tres modelos principales.



---



## 10.1 Curvas paramétricas



Una curva paramétrica se define mediante:



[

x=x(t)

]



[

y=y(t)

]



para:



[

t\in[t_0,t_1]

]



Este modelo debe utilizarse para:



* trazos;

* contornos abiertos;

* contornos cerrados;

* ondas;

* espirales;

* arcos;

* formas que no cumplen la prueba de la línea vertical.



Una curva paramétrica debe incluir:



* expresión para (x(t));

* expresión para (y(t));

* dominio de (t);

* color;

* grosor;

* política de muestreo;

* y opcionalmente cierre del trazo.



---



## 10.2 Campos implícitos



Un campo implícito se define como:



[

F(x,y)

]



y una regla de pertenencia, por ejemplo:



[

F(x,y)\leq \kappa

]



Debe utilizarse para:



* regiones cerradas;

* máscaras;

* figuras con huecos;

* uniones;

* intersecciones;

* diferencias;

* contornos de nivel;

* formas definidas por distancia.



Un campo implícito debe incluir:



* expresión escalar;

* región de evaluación;

* umbral;

* modo de relleno o contorno;

* color o campo de color asociado.



---



## 10.3 Campos de color



Un campo de color se define como:



[

C(x,y)=

\big(

R(x,y),

G(x,y),

B(x,y),

A(x,y)

\big)

]



Debe utilizarse para:



* gradientes complejos;

* iluminación regular;

* sombras;

* variaciones cromáticas periódicas;

* texturas matemáticas simples;

* modulación de alfa.



En la versión experimental inicial, puede restringirse a:



* un campo escalar combinado con una paleta o rampa;

* o cuatro componentes escalares independientes, si el perfil lo permite.



---



## 11. Unificación conceptual



Las funciones explícitas del tipo:



[

y=f(x)

]



no necesitan constituir necesariamente una categoría de ejecución separada.



Pueden representarse como una curva paramétrica:



[

x(t)=t

]



[

y(t)=f(t)

]



Esta equivalencia permite reducir el número de mecanismos normativos del renderer.



No obstante, el compilador puede conservar internamente candidatos explícitos porque:



* son más fáciles de ajustar;

* permiten algoritmos especializados;

* tienen parámetros más interpretables;

* y pueden serializarse de forma más compacta en perfiles futuros.



---



## 12. Lenguaje funcional cerrado



El perfil debe definir un lenguaje funcional cerrado (L_F).



Una expresión válida debe construirse únicamente con nodos registrados y versionados.



La forma abstracta inicial puede representarse como:



```text

Expression :=

    Constant

    | InputX

    | InputY

    | InputT

    | Unary(Expression)

    | Binary(Expression, Expression)

    | PrimitiveField(Parameters)

```



No se permite almacenar:



* texto matemático libre;

* código fuente;

* expresiones interpretadas por un parser general;

* bytecode externo;

* scripts;

* callbacks;

* nombres de funciones dinámicos;

* ni extensiones no declaradas.



Cada nodo debe tener:



* identificador numérico;

* aridad fija;

* tipos de entrada;

* tipo de salida;

* semántica exacta;

* costo estimable;

* reglas de validación;

* codificación binaria definida.



---



## 13. Sistema de tipos funcional



El lenguaje funcional debe ser tipado.



Se proponen los siguientes tipos mínimos:



```text

Scalar

Vec2

Color

```



Opcionalmente:



```text

BooleanMask

```



aunque una máscara puede representarse inicialmente como un `Scalar` comparado contra un umbral.



Las reglas de tipado deben impedir expresiones como:



* sumar un color a una coordenada;

* usar un vector donde se espera un escalar;

* aplicar seno directamente a un color;

* comparar estructuras incompatibles.



Toda expresión debe poder validarse estáticamente antes de la ejecución.



---



## 14. Nodos terminales



Los terminales mínimos recomendados son:



### 14.1 `Constant`



Valor escalar finito.



### 14.2 `InputX`



Coordenada horizontal actual.



### 14.3 `InputY`



Coordenada vertical actual.



### 14.4 `InputT`



Parámetro de curva.



### 14.5 `Parameter`



Referencia a un parámetro almacenado en la definición funcional.



### 14.6 `ColorConstant`



Color RGBA resuelto.



Los parámetros no deben buscarse por nombre en runtime. Deben resolverse mediante índices validados.



---



## 15. Operadores escalares mínimos



La gramática inicial puede admitir:



* suma;

* resta;

* multiplicación;

* negación;

* valor absoluto;

* mínimo;

* máximo;

* clamp;

* seno;

* coseno;

* cuadrado;

* raíz segura;

* interpolación lineal;

* smoothstep fijo.



Formalmente:



[

a+b

]



[

a-b

]



[

a\cdot b

]



[

-a

]



[

|a|

]



[

\min(a,b)

]



[

\max(a,b)

]



[

\sin(a)

]



[

\cos(a)

]



[

a^2

]



La división general no debe incluirse inicialmente.



Si se incorpora una operación de división, debe ser una operación segura y normativamente definida:



[

\operatorname{safeDiv}(a,b,\delta)

]



con comportamiento explícito cuando:



[

|b|<\delta

]



Tampoco deben admitirse inicialmente:



* logaritmos;

* potencias reales arbitrarias;

* tangente;

* funciones con singularidades no controladas;

* recursión;

* integrales;

* derivación runtime;

* sumatorias de longitud variable.



---



## 16. Primitivas funcionales geométricas



Para evitar que toda forma tenga que reconstruirse desde operadores elementales, el perfil puede incluir nodos geométricos cerrados.



Se recomiendan inicialmente:



* distancia a círculo;

* distancia a elipse;

* distancia a rectángulo;

* distancia a rectángulo redondeado;

* distancia a segmento;

* distancia a cápsula;

* distancia a línea.



Ejemplo conceptual de círculo:



[

d_c(x,y)=

\sqrt{(x-c_x)^2+(y-c_y)^2}-r

]



Estos nodos deben tratarse como operaciones primitivas normativas, no como código expandido dinámicamente.



Su incorporación tiene varias ventajas:



* menor tamaño;

* mayor estabilidad;

* validación simple;

* ejecución rápida;

* semántica uniforme entre renderizadores.



---



## 17. Composición mediante funciones de distancia



Las funciones de distancia permiten construir formas complejas mediante operadores cerrados.



### 17.1 Unión



[

d_{\cup}(x,y)=\min(d_1(x,y),d_2(x,y))

]



### 17.2 Intersección



[

d_{\cap}(x,y)=\max(d_1(x,y),d_2(x,y))

]



### 17.3 Diferencia



[

d_{\setminus}(x,y)=

\max(d_1(x,y),-d_2(x,y))

]



### 17.4 Borde



Una banda de grosor aproximado (g) puede obtenerse mediante:



[

|d(x,y)|\leq g

]



La combinación de estas operaciones permite describir:



* figuras perforadas;

* uniones suaves o duras;

* máscaras complejas;

* iconografía compuesta;

* contornos compactos.



Las variantes de unión suave no deben añadirse hasta definir exactamente su semántica numérica y costo.



---



## 18. Transformaciones funcionales



Una función puede evaluarse en coordenadas transformadas.



Para una transformación afín (T), puede utilizarse:



[

F_T(p)=F(T^{-1}p)

]



Esto permite reutilizar una misma función bajo:



* traslación;

* escala;

* rotación;

* reflexión, si el perfil la admite.



Las transformaciones pueden aplicarse mediante el estado gráfico existente o mediante nodos funcionales explícitos.



La versión inicial debe evitar duplicar ambos mecanismos sin necesidad.



La política recomendada es:



* usar el estado gráfico SIC para transformaciones globales de la instancia;

* usar transformaciones internas solo cuando formen parte esencial de la composición de la función.



---



## 19. Representación de expresiones



La expresión funcional debe materializarse como un árbol o grafo acíclico dirigido.



### 19.1 Árbol funcional



Cada uso de un nodo contiene su propia copia.



Ventajas:



* serialización simple;

* validación directa.



Desventajas:



* puede repetir subexpresiones.



### 19.2 Grafo funcional



Varias operaciones pueden referenciar un mismo nodo previo.



Ventajas:



* deduplicación;

* menor tamaño;

* menor evaluación repetida.



Desventajas:



* validación más compleja;

* requiere controlar dependencias.



La recomendación inicial es usar una lista de nodos en orden topológico:



```text

Node 0: InputX

Node 1: Parameter[0]

Node 2: Multiply(Node0, Node1)

Node 3: Sin(Node2)

```



Toda referencia debe apuntar únicamente a nodos anteriores.



Esta regla garantiza:



* ausencia de ciclos;

* evaluación finita;

* validación lineal;

* materialización sencilla.



---



## 20. Canonicalización funcional



Antes de emitir una expresión, el compilador debe normalizarla.



La canonicalización puede incluir:



* plegado de constantes;

* eliminación de sumas con cero;

* eliminación de multiplicaciones por uno;

* simplificación de negaciones dobles;

* orden estable de operandos conmutativos;

* deduplicación de subexpresiones;

* eliminación de nodos no utilizados;

* normalización de parámetros;

* cuantización controlada;

* reducción de precisión cuando no aumenta el error fuera del umbral.



Ejemplos:



[

x+0\rightarrow x

]



[

x\cdot1\rightarrow x

]



[

-(-x)\rightarrow x

]



[

\min(x,x)\rightarrow x

]



La canonicalización debe ser determinista. Dos expresiones semánticamente equivalentes bajo las reglas reconocidas deben tender a una forma serial estable.



---



## 21. Componedor Funcional



El **Componedor Funcional** debe implementarse como un subsistema separado dentro de `Sic.Compiler`.



Su responsabilidad es producir candidatos funcionales, no emitirlos automáticamente como solución final.



La arquitectura recomendada es:



```text

Sic.Compiler/

  Functional/

    DomainExtraction

    FunctionFamilyRegistry

    CandidateSeeding

    ParameterFitting

    ExpressionComposition

    ResidualAnalysis

    ComplexityPruning

    FunctionalCanonicalization

    FunctionalCosting

    FunctionalVerification

    FunctionalEmission

```



---



## 22. Flujo general del componedor



El flujo recomendado es:



```text

Región raster

    -> extracción de dominio

    -> clasificación funcional

    -> generación de familias candidatas

    -> ajuste paramétrico

    -> evaluación de residuo

    -> composición progresiva

    -> poda de complejidad

    -> canonicalización

    -> estimación de costo

    -> render de verificación

    -> candidato funcional

```



El candidato funcional debe regresar al conjunto general de candidatos del compilador.



Después competirá contra:



* polígono;

* primitiva geométrica;

* gradiente;

* símbolo;

* patrón;

* representación residual;

* o rechazo.



---



## 23. Extracción del dominio



La síntesis funcional no debe operar ciegamente sobre el PNG completo.



Debe recibir una unidad de análisis identificada por las etapas previas del compilador.



La unidad puede ser:



* un contorno;

* una máscara binaria;

* una región segmentada;

* un campo de alfa;

* una banda de borde;

* un bloque de color;

* un conjunto de puntos;

* una textura local;

* una región residual.



Cada unidad debe acompañarse de:



* bounding box;

* coordenadas locales;

* estadísticas de color;

* máscara;

* muestras;

* nivel de confianza de la segmentación;

* contexto de superposición.



---



## 24. Clasificación funcional preliminar



Antes de ajustar funciones, el componedor debe clasificar la naturaleza aproximada del objetivo.



Clases iniciales sugeridas:



* curva monovaluada;

* curva paramétrica abierta;

* curva paramétrica cerrada;

* región implícita;

* región compatible con distancia;

* campo radial;

* campo periódico;

* campo lineal;

* campo de color separable;

* no apto.



Esta clasificación no necesita ser perfecta. Su función es reducir el espacio de búsqueda.



---



## 25. Registro de familias funcionales



Debe existir un `FunctionFamilyRegistry`.



Cada familia debe declarar:



* identificador;

* tipo de salida;

* cantidad de parámetros;

* rango válido de parámetros;

* costo base;

* método de inicialización;

* método de ajuste;

* reglas de canonicalización;

* restricciones de dominio;

* estimación de estabilidad;

* compatibilidad con perfiles.



Familias iniciales recomendadas:



### Curvas



[

y=a

]



[

y=ax+b

]



[

y=ax^2+bx+c

]



[

y=a\sin(bx+c)+d

]



[

y=a\cos(bx+c)+d

]



### Curvas paramétricas



* círculo;

* elipse;

* arco;

* espiral limitada;

* serie armónica corta.



### Campos



* lineal;

* radial;

* distancia a primitiva;

* combinación booleana de distancias;

* campo sinusoidal 2D;

* producto o suma separable.



El registro debe ser cerrado para cada versión del perfil.



---



## 26. Ajuste paramétrico



El ajuste paramétrico recibe una estructura conocida y busca sus parámetros.



Sea una familia:



[

f(x;\theta)

]



y un conjunto de muestras:



[

Q={q_1,q_2,\dots,q_n}

]



El sistema busca:



[

\theta^*=

\arg\min_{\theta}

E(f,\theta,Q)

]



La función de error dependerá del tipo de representación.



### 26.1 Curvas



Puede utilizarse distancia punto-curva.



### 26.2 Máscaras



Puede utilizarse:



* error de cobertura;

* intersección sobre unión;

* distancia a borde;

* error de clasificación interior/exterior.



### 26.3 Campos de color



Puede utilizarse:



* error absoluto por canal;

* error cuadrático;

* error sobre alfa;

* error perceptual, si el perfil lo incorpora formalmente.



El algoritmo de ajuste debe ser reproducible bajo la misma configuración.



---



## 27. Síntesis de estructura



Cuando una familia simple no explique suficientemente la región, el componedor puede modificar la estructura de la expresión.



Ejemplo progresivo:



[

f_0(x)=a

]



[

f_1(x)=a+bx

]



[

f_2(x)=a+bx+cx^2

]



[

f_3(x)=a+bx+cx^2+d\sin(\omega x+\phi)

]



El crecimiento debe producirse únicamente cuando la mejora marginal lo justifique.



Sea:



[

\Delta E=E(f_k)-E(f_{k+1})

]



y:



[

\Delta S=S(f_{k+1})-S(f_k)

]



La extensión puede aceptarse cuando:



[

\frac{\Delta E}{\Delta S}>\tau_{\mathrm{ganancia}}

]



sujeto también a los límites de render y complejidad.



---



## 28. Estrategia de búsqueda progresiva



La versión inicial debe evitar búsqueda simbólica exhaustiva.



Se recomienda una estrategia por niveles:



### Nivel 0 — Primitivas directas



* constante;

* línea;

* círculo;

* elipse;

* rectángulo;

* gradiente lineal;

* campo radial.



### Nivel 1 — Familias simples



* cuadrática;

* seno;

* coseno;

* distancia a segmento;

* curva paramétrica básica.



### Nivel 2 — Transformaciones



* traslación;

* escala;

* rotación;

* cambio de frecuencia;

* cambio de fase.



### Nivel 3 — Composición binaria



* suma;

* resta;

* mínimo;

* máximo;

* multiplicación limitada.



### Nivel 4 — Corrección residual



Agregar un término de baja amplitud que explique el residuo dominante.



La búsqueda debe detenerse cuando ocurra cualquiera de las siguientes condiciones:



* error aceptable;

* presupuesto agotado;

* mejora marginal insuficiente;

* expresión demasiado grande;

* costo de render excesivo;

* inestabilidad;

* dominio no válido.



---



## 29. Análisis residual



Sea una reconstrucción parcial:



[

\hat{R}_k

]



El residuo es:



[

D_k=R-\hat{R}_k

]



El componedor puede analizar el residuo para determinar si existe estructura adicional.



Ejemplos:



* periodicidad residual;

* sesgo lineal;

* componente radial;

* asimetría;

* detalle local;

* error concentrado en bordes.



Solo debe añadirse una nueva función cuando el residuo muestre una regularidad que pueda representarse compactamente.



El sistema no debe perseguir indefinidamente ruido residual.



---



## 30. Poda de complejidad



Después de construir una expresión candidata, el sistema debe intentar eliminar componentes.



Para cada nodo o subexpresión (g), puede evaluarse:



[

f^{-g}

]



Si la eliminación de (g) produce una degradación menor al umbral:



[

E(f^{-g})-E(f)<\tau_p

]



entonces (g) debe eliminarse.



La poda debe considerar:



* nodos;

* parámetros;

* armónicos;

* transformaciones;

* subexpresiones duplicadas.



El resultado final debe favorecer expresiones pequeñas y explicables.



---



## 31. Competencia entre representaciones



Una solución funcional nunca debe imponerse automáticamente.



Para una misma región, el compilador puede tener candidatos como:



```text

FillPolygonCandidate

BezierCandidate

SymbolCandidate

FunctionalCurveCandidate

ImplicitFieldCandidate

RasterFallbackCandidate

```



Todos deben evaluarse mediante un contrato común:



```text

RepresentationCandidate

  EstimatedSerializedSize

  MeasuredVisualError

  EstimatedRenderCost

  StructuralComplexity

  NumericalRisk

  ProfileCompatibility

```



La selección final debe ser agnóstica respecto al origen del candidato.



---



## 32. Modelo de costo extendido



Se propone la siguiente función:



[

J(c)=

\lambda_s\widehat{S}(c)

+

\lambda_e\widehat{E}(c)

+

\lambda_r\widehat{R}(c)

+

\lambda_c\widehat{C}(c)

+

\lambda_n\widehat{N}(c)

]



donde las magnitudes normalizadas son:



* (\widehat{S}): tamaño serial;

* (\widehat{E}): error visual;

* (\widehat{R}): costo de render;

* (\widehat{C}): complejidad estructural;

* (\widehat{N}): riesgo numérico.



El perfil debe definir pesos distintos según su objetivo.



### Perfil de tamaño



Prioriza:



[

\lambda_s

]



### Perfil de fidelidad



Prioriza:



[

\lambda_e

]



### Perfil runtime



Prioriza:



[

\lambda_r

]



### Perfil conservador



Penaliza fuertemente:



[

\lambda_c,\lambda_n

]



---



## 33. Error visual funcional



El error debe medirse después de rasterizar el candidato mediante la misma máquina o semántica que usará la ejecución real.



Las métricas mínimas pueden incluir:



* error absoluto medio por canal;

* error máximo;

* cobertura del error;

* error sobre alfa;

* error sobre borde;

* intersección sobre unión para máscaras;

* distancia media entre contornos;

* percentil alto de distancia al borde.



Para curvas puede definirse:



[

E_{\mathrm{curva}}=

\frac{1}{n}

\sum_{i=1}^{n}

d(q_i,\gamma)^2

]



Para regiones:



[

E_{\mathrm{máscara}}=

1-

\frac{|M\cap\hat{M}|}{|M\cup\hat{M}|}

]



El perfil debe declarar qué métricas son normativas para aceptar un candidato.



---



## 34. Estabilidad numérica



Una expresión pequeña no debe aceptarse si produce comportamiento numéricamente frágil.



Deben penalizarse o rechazarse:



* parámetros extremadamente grandes;

* frecuencias excesivas;

* cancelaciones severas;

* discontinuidades no justificadas;

* divisores cercanos a cero;

* valores no finitos;

* sensibilidad extrema a cuantización;

* cambios grandes por perturbaciones mínimas del parámetro.



Puede estimarse una sensibilidad:



[

\kappa_f\approx

\frac{|\Delta f|}{|\Delta\theta|}

]



No se exige un cálculo exacto de número de condición, pero sí pruebas prácticas de robustez ante cuantización.



---



## 35. Cuantización de parámetros



Después del ajuste en alta precisión, el compilador debe probar cómo cambia el resultado al serializar los parámetros en la precisión del formato.



El proceso recomendado es:



```text

parámetros de ajuste

    -> cuantización candidata

    -> render cuantizado

    -> medición de error

    -> aceptación o aumento de precisión

```



No debe estimarse la fidelidad únicamente con los valores internos de optimización.



El resultado verificado debe corresponder a los valores realmente emitidos.



---



## 36. Perfil Funcional Experimental



El perfil funcional debe declarar explícitamente:



* nodos permitidos;

* profundidad máxima;

* número máximo de nodos;

* número máximo de parámetros;

* tipos de salida permitidos;

* precisión numérica;

* regiones máximas;

* política de muestreo;

* límites de instrucciones;

* costo máximo estimado;

* operaciones de render admitidas.



Ejemplo conceptual:



```text

FunctionalProfileV01

  MaxNodeCount = 32

  MaxDepth = 8

  MaxParameterCount = 24

  MaxCurveSamples = 4096

  MaxFieldEvaluations = CanvasPixels

  MaxFunctionResources = 256

  AllowTrigonometricNodes = true

  AllowSafeDivision = false

  AllowColorFields = experimental

```



Los valores definitivos deben calibrarse mediante benchmarking.



---



## 37. Presupuestos separados



Deben distinguirse tres presupuestos.



### 37.1 Presupuesto de búsqueda



Limita:



* candidatos explorados;

* iteraciones de optimización;

* tiempo de compilación;

* memoria;

* profundidad de composición.



### 37.2 Presupuesto serial



Limita:



* nodos;

* parámetros;

* bytes;

* recursos funcionales.



### 37.3 Presupuesto de ejecución



Limita:



* evaluaciones;

* muestras;

* píxeles afectados;

* profundidad;

* recursos instanciados;

* operaciones matemáticas.



Un candidato puede ser válido bajo un presupuesto y rechazado bajo otro.



---



## 38. Integración con la ISA



La extensión funcional no debe incorporar una instrucción distinta para cada fórmula matemática.



Se recomienda separar:



1. **definición funcional reutilizable**;

2. **operación gráfica que consume la función**.



Se proponen conceptualmente las siguientes operaciones:



```text

DRAW_PARAMETRIC_CURVE

FILL_IMPLICIT_FIELD

STROKE_IMPLICIT_FIELD

FILL_COLOR_FIELD

```



La función debe almacenarse como un recurso funcional referenciado mediante un identificador.



Esto permite:



* reutilizar una función;

* aplicarle transformaciones;

* separar definición y uso;

* validar recursos antes de ejecutar el stream;

* evitar expresiones grandes repetidas en múltiples instrucciones.



Los nombres y opcodes definitivos deben reservarse en una versión o perfil posterior. No deben introducirse silenciosamente en la ISA base v0.1.



---



## 39. Recurso funcional



Se propone una entidad conceptual:



```text

SicFunctionResource

  FunctionId

  FunctionType

  InputDomain

  OutputType

  Parameters

  Nodes

  Bounds

  EvaluationHints

```



### `FunctionType`



Puede ser:



```text

ScalarField

ParametricCurve

ColorField

SignedDistanceField

```



### `InputDomain`



Puede incluir:



* (x,y);

* (t);

* región;

* intervalo;

* normalización de coordenadas.



### `Bounds`



Delimita el espacio donde la función puede afectar el canvas.



Los bounds deben ser obligatorios siempre que permitan evitar evaluación fuera de regiones útiles.



---



## 40. Serialización propuesta



La extensión puede materializar recursos funcionales mediante un chunk experimental:



```text

FUNC

```



Cada chunk `FUNC` podría contener:



```text

FunctionId: u16

FunctionType: u8

OutputType: u8

Flags: u16

BoundsX: f32

BoundsY: f32

BoundsW: f32

BoundsH: f32

ParameterCount: u16

NodeCount: u16

Parameters[]

Nodes[]

```



Esta estructura es conceptual y no modifica todavía el formato normativo v0.1.



Un perfil que soporte `FUNC` debe:



* declarar versión;

* declarar compatibilidad;

* marcar el chunk como crítico;

* rechazar el archivo en renderizadores que no soporten el perfil;

* validar todos los nodos antes de ejecutar.



---



## 41. Instrucción de curva paramétrica



Conceptualmente:



```text

DRAW_PARAMETRIC_CURVE

  FunctionId

  T0

  T1

  Thickness

  Color

  SamplingPolicy

```



La función referenciada debe producir `Vec2`.



El renderer debe evaluar:



[

\gamma(t)=\big(x(t),y(t)\big)

]



y rasterizar una aproximación poligonal determinista.



---



## 42. Instrucción de campo implícito



Conceptualmente:



```text

FILL_IMPLICIT_FIELD

  FunctionId

  Region

  Threshold

  Color

```



La función referenciada debe producir `Scalar`.



Para cada punto o muestra:



[

F(x,y)\leq\kappa

]



determina la pertenencia a la región.



Para una función de distancia con signo, normalmente:



[

\kappa=0

]



---



## 43. Instrucción de contorno implícito



Conceptualmente:



```text

STROKE_IMPLICIT_FIELD

  FunctionId

  Region

  IsoValue

  Thickness

  Color

```



Puede definirse una banda:



[

|F(x,y)-\kappa|\leq g

]



Sin embargo, esta aproximación solo es geométricamente correcta si la función tiene propiedades compatibles con distancia.



Por ello, el perfil debe distinguir:



* campo escalar general;

* función de distancia con signo.



Un campo escalar general no debe asumir automáticamente semántica métrica.



---



## 44. Instrucción de campo de color



Conceptualmente:



```text

FILL_COLOR_FIELD

  FunctionId

  Region

```



La función debe producir un color válido.



Una variante más simple para el perfil inicial es:



```text

FILL_SCALAR_RAMP

  FunctionId

  Region

  RampId

```



donde la función produce:



[

v\in[0,1]

]



y una rampa convierte (v) en color.



Esta segunda opción es más compacta, más fácil de validar y probablemente más adecuada para una primera implementación.



---



## 45. Política de muestreo de curvas



Una función continua debe materializarse sobre un raster discreto.



La política de muestreo debe ser determinista.



Las opciones posibles son:



* número fijo de muestras;

* paso fijo;

* subdivisión adaptativa acotada;

* tolerancia geométrica fija.



La versión inicial puede usar una subdivisión adaptativa con:



* tolerancia explícita;

* profundidad máxima;

* número máximo de segmentos;

* orden de recorrido fijo.



El algoritmo no puede depender de:



* velocidad del hardware;

* tiempo disponible;

* paralelismo no determinista;

* criterios internos no versionados.



---



## 46. Evaluación de campos



Un campo implícito o de color puede evaluarse por píxel o mediante bloques.



La semántica normativa debe definirse en términos del resultado, no de una optimización específica.



El renderer puede utilizar:



* evaluación directa;

* vectorización;

* SIMD;

* GPU;

* culling por bounds;

* tiles;

* caché.



Siempre que preserve:



* resultado determinista;

* precisión requerida;

* política de muestreo;

* composición alfa;

* clipping.



---



## 47. Antialiasing funcional



El antialiasing de funciones debe tratarse con cautela.



Una primera versión puede utilizar:



* cobertura binaria;

* supersampling fijo;

* estimación mediante distancia cuando la función sea una SDF válida.



No debe permitirse que cada implementación elija arbitrariamente una política visual distinta si eso produce diferencias significativas.



El perfil debe declarar:



* número de muestras;

* patrón de submuestras;

* regla de mezcla;

* redondeo;

* precisión.



---



## 48. Determinismo



Toda evaluación funcional debe depender únicamente de:



* nodos;

* parámetros;

* coordenadas;

* dominio;

* perfil;

* estado gráfico;

* semántica versionada.



No puede depender de:



* reloj;

* hardware;

* librerías matemáticas con comportamiento no controlado;

* semilla implícita;

* orden de hilos;

* datos externos.



Las funciones trigonométricas requieren especial atención.



El perfil debe decidir entre:



1. exigir tolerancia visual entre implementaciones;

2. definir una aproximación matemática normativa;

3. restringir el perfil a un backend de referencia;

4. cuantizar resultados intermedios.



La decisión debe documentarse antes de considerar estable el perfil.



---



## 49. Seguridad



La extensión funcional amplía la superficie de ataque de SIC y debe mantenerse dentro del modelo de seguridad.



Se prohíbe:



* recursión funcional;

* ciclos entre nodos;

* llamadas dinámicas;

* acceso a memoria;

* acceso a archivos;

* acceso a red;

* loops;

* evaluación de texto;

* funciones proporcionadas por plugins dentro del archivo;

* asignación dinámica;

* generación de nuevos nodos en runtime.



Todo recurso debe validarse antes de ejecutarse.



---



## 50. Límites de seguridad funcional



Deben existir límites equivalentes a:



```text

MaxFunctionCount

MaxFunctionNodeCount

MaxFunctionDepth

MaxFunctionParameterCount

MaxFunctionReferenceDepth

MaxCurveSegments

MaxFieldPixelEvaluations

MaxFunctionalInstructionExecutions

MaxFunctionalWorkUnits

```



Puede definirse una unidad abstracta de trabajo:



[

W(f)=

N_{\mathrm{evaluaciones}}

\cdot

C_{\mathrm{nodos}}

]



El runtime debe rechazar o abortar antes de superar:



[

W_{\max}

]



La estimación debe ser conservadora y realizarse antes de la ejecución cuando sea posible.



---



## 51. Fallos funcionales



Se consideran errores fatales:



* nodo desconocido;

* referencia fuera de rango;

* ciclo;

* profundidad excesiva;

* tipo incompatible;

* parámetro no finito;

* dominio inválido;

* bounds inválidos;

* función inexistente;

* salida no finita;

* presupuesto excedido;

* opcode funcional no soportado;

* cantidad de muestras fuera de límites.



No debe existir reparación silenciosa.



---



## 52. Política de valores no finitos



Ninguna operación puede producir de forma válida:



* `NaN`;

* `+Infinity`;

* `-Infinity`.



El perfil debe preferir operaciones totales o seguras.



Cuando una operación pueda salir de dominio, debe:



* estar prohibida;

* usar una variante segura;

* o definir un resultado normativo finito.



Ejemplo:



[

\operatorname{safeSqrt}(x)=\sqrt{\max(x,0)}

]



Esta operación es distinta de una raíz cuadrada general y debe tener su propio identificador semántico.



---



## 53. Integración con el selector de formato



El Sistema de Selección de Formato puede incorporar señales que indiquen potencial funcional.



Se proponen features como:



```text

FunctionalPeriodicityScore

ImplicitShapeScore

ContourSmoothnessScore

RadialStructureScore

SignedDistanceFitScore

FunctionalResidualScore

```



Una imagen con alta estructura funcional puede recibir mayor puntuación para SIC, incluso si no está compuesta por primitivas geométricas convencionales.



Sin embargo, el selector solo debe estimar potencial.



El compilador conserva el derecho de rechazar después del ajuste real.



---



## 54. Integración con la segmentación



La segmentación debe dejar de buscar únicamente regiones compatibles con figuras prefijadas.



Debe poder producir regiones candidatas a:



* ajuste de curva;

* ajuste de campo;

* ajuste de distancia;

* análisis periódico;

* modelado residual.



Cada región puede tener múltiples interpretaciones simultáneas.



Ejemplo:



```text

RegionCandidate

  PolygonLikelihood

  CircleLikelihood

  GradientLikelihood

  FunctionalCurveLikelihood

  ImplicitFieldLikelihood

```



---



## 55. Integración con `PrimitiveFitting`



El componente actual `PrimitiveFitting` puede evolucionar hacia un sistema más general:



```text

RepresentationFitting

  PrimitiveFitting

  CurveFitting

  FunctionalFitting

  FieldFitting

  SymbolFitting

```



El ajuste funcional no debe invadir ni reemplazar el ajuste de primitivas simples.



Un círculo debe seguir emitiéndose como `FILL_CIRCLE` cuando esa opción sea más pequeña y rápida que una expresión de distancia equivalente.



---



## 56. Integración con símbolos



Una función puede convertirse en recurso reutilizable.



Si una misma forma funcional aparece múltiples veces bajo transformaciones distintas, el compilador puede:



1. definir una sola función;

2. instanciarla mediante estado gráfico;

3. variar parámetros permitidos;

4. reutilizar una rampa o estilo.



No obstante, los parámetros variables por instancia deben definirse cuidadosamente.



La versión inicial puede limitar la reutilización a funciones completamente idénticas bajo transformaciones externas.



---



## 57. Parametrización por instancia



Una versión futura puede permitir funciones con parámetros expuestos por instancia.



Ejemplo:



```text

Function: CircleSdf(cx, cy, r)

Instance A: r = 10

Instance B: r = 14

```



Esta capacidad podría reducir tamaño, pero aumenta complejidad de:



* validación;

* serialización;

* costo;

* caché;

* equivalencia;

* seguridad.



Por ello, no debe formar parte obligatoria del primer perfil funcional.



---



## 58. Representación híbrida por región



Una región no necesita representarse completamente mediante una función.



Puede utilizarse:



[

R=

R_{\mathrm{funcional}}

+

R_{\mathrm{residual}}

]



Por ejemplo:



* una función describe la forma principal;

* un polígono corrige una irregularidad;

* un símbolo añade detalle;

* un pequeño bloque raster residual conserva microtextura.



Esta arquitectura híbrida puede ser más efectiva que forzar toda la región a una única familia.



Sin embargo, cualquier fallback raster requeriría una extensión formal adicional del ecosistema SIC y no debe asumirse como existente en v0.1.



---



## 59. Modos del componedor



### 59.1 Modo conservador



Solo acepta:



* familias simples;

* expresiones pequeñas;

* mejora clara de tamaño;

* error bajo;

* alta estabilidad.



### 59.2 Modo equilibrado



Permite composición limitada y corrección residual funcional.



### 59.3 Modo exploratorio



Amplía:



* profundidad;

* familias;

* iteraciones;

* tiempo de búsqueda.



Este modo es útil para investigación, pero no debe ser el predeterminado en producción.



### 59.4 Modo exacto



Solo acepta representaciones que cumplan igualdad o tolerancia exacta definida por el perfil.



En la práctica, será poco común para funciones continuas obtenidas desde raster, salvo casos generados originalmente por reglas equivalentes.



---



## 60. Reporte del componedor



Cada intento debe producir un reporte estructurado.



Campos sugeridos:



```text

RegionId

FunctionalAttempted

FunctionalClass

FamiliesEvaluated

CandidatesGenerated

CandidatesPruned

BestExpressionNodeCount

BestExpressionDepth

ParameterCount

FitIterations

SearchTimeMs

SerializedSizeEstimate

RenderCostEstimate

VisualError

ContourError

AlphaError

NumericalRisk

Accepted

RejectReason

CompetingCandidateType

```



El reporte debe permitir explicar por qué una función fue:



* elegida;

* descartada;

* simplificada;

* o reemplazada por otra representación.



---



## 61. Métricas específicas



Además de las métricas generales de SIC, deben medirse:



### Compilación



* `FunctionalSearchTimeMs`

* `FunctionalCandidatesEvaluated`

* `ParameterFitIterations`

* `ExpressionNodesBeforePruning`

* `ExpressionNodesAfterPruning`



### Representación



* `FunctionResourceCount`

* `FunctionalInstructionCount`

* `FunctionParameterBytes`

* `FunctionNodeBytes`

* `FunctionalSizeSavingsVsPolygon`



### Render



* `FunctionEvaluations`

* `AverageNodesPerEvaluation`

* `CurveSegmentCount`

* `FieldPixelsEvaluated`

* `FunctionalRenderTimeMs`



### Calidad



* `MeanContourDistance`

* `MaxContourDistance`

* `MaskIoU`

* `FunctionalResidualError`

* `QuantizationErrorDelta`



---



## 62. Benchmarking comparativo



Cada caso funcional debe compararse al menos contra:



* mejor primitiva simple;

* polígono simplificado;

* curva convencional, si existe;

* PNG original;

* programa SIC sin perfil funcional.



Ejemplo de tabla:



| Representación | Bytes | Error |   Render |  Complejidad |

| -------------- | ----: | ----: | -------: | -----------: |

| Polígono       |  2100 |  0.20 |     bajo | 256 vértices |

| Bézier         |   220 |  0.80 |     bajo |  8 segmentos |

| Seno           |    44 |  1.40 | muy bajo |    1 término |

| Seno compuesto |    68 |  0.45 |     bajo |   2 términos |



La función solo demuestra valor si mejora el frente de Pareto de las soluciones existentes.



---



## 63. Casos mínimos de prueba



### Caso A — Línea inclinada



Objetivo:



* ajustar una función lineal;

* comprobar que compite contra una primitiva equivalente;

* verificar que no se emite si existe una instrucción más compacta.



### Caso B — Onda sinusoidal



Objetivo:



* detectar periodicidad;

* ajustar amplitud, frecuencia, fase y desplazamiento;

* comparar contra polígono.



### Caso C — Círculo



Objetivo:



* detectar que `FILL_CIRCLE` es preferible a una función implícita general.



### Caso D — Forma perforada



Objetivo:



* componer diferencia entre dos campos de distancia;

* comparar contra polígono con hueco.



### Caso E — Contorno paramétrico cerrado



Objetivo:



* ajustar (x(t),y(t));

* verificar cierre;

* medir error de borde.



### Caso F — Gradiente radial modificado



Objetivo:



* probar campo escalar más rampa;

* comparar contra `FILL_RADIAL_GRADIENT`.



### Caso G — Textura periódica



Objetivo:



* ajustar campo sinusoidal 2D;

* verificar costo de evaluación.



### Caso H — Región irregular



Objetivo:



* comprobar rechazo funcional;

* seleccionar polígono u otra representación.



### Caso I — Fotografía



Objetivo:



* evitar que el componedor intente una búsqueda costosa innecesaria.



### Caso J — Expresión maliciosa



Objetivo:



* comprobar límites de nodos, referencias y profundidad.



---



## 64. Criterios de aceptación temprana



El perfil funcional puede considerarse técnicamente viable si:



1. produce recursos válidos y deterministas;

2. ajusta correctamente familias simples;

3. reduce tamaño frente a polígonos en casos periódicos o matemáticamente regulares;

4. mantiene tiempos de render razonables;

5. rechaza regiones no aptas;

6. evita expresiones inestables;

7. conserva compatibilidad arquitectónica con el resto de SIC;

8. genera reportes reproducibles;

9. no requiere ejecución arbitraria;

10. puede desactivarse sin afectar el perfil mínimo.



---



## 65. Criterios de fracaso



Se considerarían señales negativas:



* búsqueda funcional excesivamente lenta;

* expresiones mayores que los polígonos sustituidos;

* diferencias visuales difíciles de controlar;

* alta divergencia entre renderizadores;

* uso frecuente de funciones complejas para casos simples;

* inestabilidad por cuantización;

* dificultad para limitar el costo de campos;

* incorporación accidental de capacidades de programación general;

* bajo porcentaje de casos donde la extensión mejora el frente costo-calidad.



---



## 66. Estrategia de implementación



### Fase 1 — Ajuste funcional fuera del formato



Construir un prototipo que:



* reciba puntos;

* ajuste línea, cuadrática y seno;

* produzca una expresión interna;

* renderice la curva;

* compare error y tamaño estimado.



Todavía no modifica la ISA ni el formato.



### Fase 2 — Campos de distancia internos



Implementar:



* círculo;

* rectángulo;

* segmento;

* unión;

* intersección;

* diferencia.



Comparar contra polígonos.



### Fase 3 — IR funcional



Crear contratos internos:



```text

FunctionalExpression

FunctionalNode

FunctionalParameter

FunctionalCandidate

```



### Fase 4 — Componedor progresivo



Añadir:



* registro de familias;

* residual;

* crecimiento;

* poda;

* canonicalización.



### Fase 5 — Renderer experimental



Construir un backend funcional separado, sin alterar aún el renderer estable.



### Fase 6 — Perfil serial experimental



Definir formalmente:



* chunk;

* nodos;

* opcodes;

* validación;

* límites.



### Fase 7 — Benchmarking



Comparar:



* tamaño;

* error;

* compilación;

* render;

* memoria.



### Fase 8 — Decisión de incorporación



Solo después de los benchmarks debe decidirse si el perfil:



* se integra al estándar;

* permanece experimental;

* se reduce;

* o se descarta.



---



## 67. Arquitectura física recomendada



```text

Sic.Compiler/

  Functional/

    Models/

      FunctionalExpression

      FunctionalNode

      FunctionalParameter

      FunctionalCandidate



    Extraction/

      ContourExtractor

      MaskExtractor

      FieldSampler



    Families/

      FunctionFamilyRegistry

      LinearFamily

      QuadraticFamily

      SinusoidalFamily

      ParametricCircleFamily

      SignedDistanceFamilies



    Fitting/

      ParameterInitializer

      ParameterOptimizer

      FitEvaluator



    Composition/

      ExpressionComposer

      ResidualAnalyzer

      CandidateExpander

      ComplexityPruner



    Verification/

      FunctionalRasterVerifier

      QuantizationVerifier

      StabilityAnalyzer



    Costing/

      FunctionalSizeEstimator

      FunctionalRenderEstimator

      FunctionalCostModel



    Emission/

      FunctionalCanonicalizer

      FunctionalIrEmitter

```



El runtime experimental puede organizarse como:



```text

Sic.Runtime.Functional/

  FunctionalValidator

  FunctionalEvaluator

  FunctionalExecutionBudget

```



Y el renderer como:



```text

Sic.Rendering.Functional/

  ParametricCurveRasterizer

  ImplicitFieldRasterizer

  ScalarRampRasterizer

```



---



## 68. Contratos conceptuales



```text

FunctionalExpression

  Id

  Kind

  Nodes

  Parameters

  Bounds

  Complexity

```



```text

FunctionalNode

  Opcode

  InputA

  InputB

  Payload

  OutputType

```



```text

FunctionalCandidate

  Expression

  Region

  EstimatedSize

  MeasuredError

  EstimatedRenderCost

  NumericalRisk

  Score

```



```text

FunctionalSynthesisProfile

  AllowedFamilies

  AllowedNodes

  SearchLimits

  SerializationLimits

  ExecutionLimits

  ErrorThresholds

  CostWeights

```



---



## 69. Principio de especialización honesta



La existencia de un componedor funcional no implica que toda imagen tenga una función compacta útil.



En un sentido trivial, cualquier raster finito puede interpolarse mediante alguna construcción matemática suficientemente compleja. Eso no significa que dicha construcción sea una buena representación.



El criterio de SIC no es:



> “¿Existe alguna función que reproduzca estos píxeles?”



El criterio correcto es:



> “¿Existe una función pequeña, estable, barata y estructuralmente significativa que reproduzca esta región mejor que las alternativas disponibles?”



Una función gigantesca que codifique implícitamente cada píxel no constituye una victoria del paradigma.



---



## 70. Consecuencia conceptual para SIC



Con esta extensión, la jerarquía descriptiva de SIC puede expresarse así:



```text

píxel

    -> región

    -> primitiva

    -> símbolo

    -> patrón

    -> función

    -> composición funcional

    -> programa SIC

```



Esto amplía el proyecto desde una representación basada principalmente en objetos gráficos hacia una representación capaz de capturar también **leyes visuales**.



SIC no solo podría decir:



> dibuja un círculo.



También podría decir:



> evalúa esta ley espacial cerrada y rellena la región que satisface su condición.



Y el compilador no solo preguntaría:



> ¿qué figura se parece a estos píxeles?



También preguntaría:



> ¿qué regla compacta explica esta estructura visual?



---



## 71. Conclusión general



El Sistema de Síntesis y Composición Funcional constituye una extensión coherente y potencialmente poderosa para SIC.



Su valor se encuentra en ampliar el espacio de representaciones disponibles sin abandonar los principios originales del proyecto.



El componedor debe poder:



* extraer estructura;

* ajustar funciones;

* componer expresiones;

* analizar residuos;

* podar complejidad;

* verificar cuantización;

* comparar candidatos;

* y rechazar soluciones deficientes.



El perfil funcional debe poder:



* almacenar expresiones cerradas;

* validarlas estáticamente;

* evaluarlas de forma finita;

* imponer presupuestos;

* producir resultados deterministas;

* y coexistir con la ISA existente.



La regla final del sistema debe ser:



> Una función no debe emitirse porque pueda aproximar una imagen, sino porque constituye una descripción SIC más compacta, fiel, estable y ejecutable que las representaciones alternativas.



De esta forma, SIC puede evolucionar de un sistema de primitivas estructuradas a un sistema más amplio de **descripción visual generativa acotada**, manteniendo la seguridad, la honestidad técnica y la especialización que definen al proyecto.



---



## 72. Resumen ejecutivo



El Sistema de Síntesis y Composición Funcional extiende el compilador PNG → SIC con un módulo capaz de ajustar y componer funciones matemáticas a partir de regiones, contornos y campos visuales.



La extensión propone:



* curvas paramétricas;

* campos implícitos;

* funciones de distancia;

* campos escalares;

* campos de color;

* y una gramática funcional cerrada.



El compilador busca expresiones mediante heurísticas acotadas, ajusta parámetros, analiza residuos, poda complejidad y compara las soluciones contra primitivas convencionales.



El archivo SIC no almacena código libre. Almacena recursos funcionales tipados, pequeños, versionados y validados.



La extensión se mantiene fuera del Perfil Mínimo Implementable y debe desarrollarse inicialmente como un perfil experimental sujeto a benchmarking.



Su hipótesis central es que determinadas estructuras visuales pueden explicarse de manera más compacta mediante leyes matemáticas que mediante listas de vértices, primitivas repetidas o datos raster explícitos.
# SIC — Sistema de Síntesis y Composición Funcional v0.1



**Estado:** Borrador técnico experimental

**Nombre oficial del proyecto:** SIC — *Sucesión Image Codec*

**Documento:** Sistema de Síntesis y Composición Funcional

**Versión del documento:** 0.1

**Clasificación:** Extensión experimental del compilador y perfil funcional derivado

**Idioma base:** Español



---



## 1. Propósito del documento



Este documento define el **Sistema de Síntesis y Composición Funcional de SIC v0.1**, una extensión experimental orientada a representar determinadas estructuras visuales mediante funciones matemáticas parametrizadas y composiciones funcionales cerradas.



El sistema tiene dos responsabilidades principales:



1. definir un **Componedor Funcional** capaz de analizar regiones, contornos, máscaras y campos de color extraídos de una imagen raster;

2. definir un **Perfil Funcional Experimental de SIC** capaz de representar y ejecutar las funciones obtenidas sin introducir código arbitrario, ambigüedad semántica ni complejidad no acotada.



La finalidad de esta extensión no es sustituir las primitivas geométricas ya existentes, sino añadir una nueva familia de representaciones candidatas al compilador.



Una región podrá seguir representándose mediante:



* rectángulos;

* círculos;

* elipses;

* polígonos;

* gradientes;

* símbolos;

* patrones;

* o, cuando resulte conveniente, mediante una función o composición funcional.



El sistema deberá seleccionar la representación que produzca el mejor equilibrio entre:



* tamaño serializado;

* fidelidad visual;

* costo de compilación;

* costo de renderizado;

* complejidad estructural;

* y estabilidad numérica.



---



## 2. Naturaleza de la propuesta



La extensión funcional parte de una observación central:



> Muchas estructuras visuales no solo pueden describirse como formas geométricas aisladas, sino como el resultado de una ley matemática evaluada sobre un dominio espacial.



Una curva puede expresarse mediante una función paramétrica.



Una región puede definirse mediante una desigualdad implícita.



Una textura o gradiente puede describirse mediante un campo escalar o de color.



Una figura compleja puede obtenerse mediante la composición de varias funciones simples.



Por tanto, el sistema propone ampliar la noción de candidato estructural del compilador:



```text

Candidato estructural =

    primitiva geométrica

    | símbolo

    | patrón

    | gradiente

    | función parametrizada

    | composición funcional

```



La función no debe elegirse por su elegancia matemática ni por el simple hecho de existir. Debe competir bajo el mismo modelo de costo que cualquier otra representación SIC.



---



## 3. Relación con el sistema SIC existente



El Sistema de Síntesis y Composición Funcional no redefine la identidad fundamental de SIC.



SIC continúa siendo:



* declarativo;

* determinista;

* finito;

* serializable;

* acotado;

* especializado;

* y selectivo.



La extensión funcional debe respetar las siguientes decisiones existentes:



1. el compilador analiza la imagen y genera candidatos estructurales;

2. la representación final debe materializarse primero como un programa SIC canónico;

3. el renderer ejecuta semántica ya validada y no descubre estructura;

4. el sistema puede rechazar una representación funcional si no resulta conveniente;

5. el lenguaje no puede admitir expresiones arbitrarias;

6. toda ejecución debe estar protegida por límites operativos.



El perfil funcional no forma parte obligatoria del Perfil Mínimo Implementable de SIC v0.1. Debe considerarse inicialmente un perfil derivado y experimental.



---



## 4. Tesis central



La tesis del sistema puede expresarse de la siguiente manera:



> Si una región visual puede aproximarse mediante una función o composición funcional cuyo costo total sea menor que el de las primitivas geométricas, polígonos o datos raster necesarios para reproducirla, entonces dicha función constituye una representación SIC candidata válida.



Sea (R) una región de la imagen y sea (f) una descripción funcional candidata. La función será útil cuando:



[

S(f)+O(f)<S(A_R)

]



donde:



* (S(f)) es el costo serializado de la función y sus parámetros;

* (O(f)) es el sobrecosto de identificación, dominio y operación de render;

* (A_R) es una representación alternativa de la misma región.



Sin embargo, el tamaño no es suficiente. También deben considerarse error y ejecución:



[

J(f)=

\lambda_s S(f)

+

\lambda_e \varepsilon(R,\hat{R}*f)

+

\lambda_r C*{\mathrm{render}}(f)

+

\lambda_c C_{\mathrm{estructura}}(f)

+

\lambda_n C_{\mathrm{numérico}}(f)

]



donde:



* (S(f)) representa el costo serial;

* (\varepsilon(R,\hat{R}_f)) representa el error de reconstrucción;

* (C_{\mathrm{render}}(f)) representa el costo esperado de evaluación y rasterización;

* (C_{\mathrm{estructura}}(f)) penaliza expresiones innecesariamente complejas;

* (C_{\mathrm{numérico}}(f)) penaliza inestabilidad, discontinuidades o dominios problemáticos;

* y los coeficientes (\lambda) son definidos por el perfil activo.



La función seleccionada no tiene que ser matemáticamente mínima. Debe ser suficientemente compacta, fiel, estable y rápida.



---



## 5. Objetivos generales



El sistema debe cumplir los siguientes objetivos:



1. detectar regiones visuales susceptibles de representación funcional;

2. ajustar parámetros de familias funcionales conocidas;

3. componer funciones simples cuando una sola familia resulte insuficiente;

4. comparar las soluciones funcionales contra primitivas SIC convencionales;

5. emitir únicamente expresiones pertenecientes a una gramática cerrada;

6. garantizar evaluación determinista;

7. limitar estrictamente el costo de compilación y ejecución;

8. conservar la capacidad de rechazo;

9. producir reportes explicables sobre las decisiones tomadas;

10. habilitar nuevas formas de compresión estructural sin convertir SIC en un lenguaje general.



---



## 6. Alcance inicial



La versión experimental v0.1 debe concentrarse en estructuras visuales como:



* curvas suaves;

* bordes periódicos;

* ondas;

* arcos;

* contornos paramétricos;

* formas cerradas simples;

* combinaciones booleanas de formas;

* campos radiales;

* sombras matemáticamente regulares;

* gradientes no cubiertos por las instrucciones actuales;

* patrones continuos;

* máscaras definibles mediante campos escalares;

* texturas procedurales de baja complejidad.



No es objetivo inicial resolver:



* fotografía;

* pintura orgánica de alta frecuencia;

* síntesis simbólica matemática irrestricta;

* descubrimiento de cualquier función imaginable;

* ejecución de código proporcionado por el usuario;

* shaders arbitrarios;

* redes neuronales embebidas;

* sistemas iterativos no acotados;

* fractales de profundidad libre;

* ecuaciones diferenciales evaluadas en runtime;

* ni expresiones dependientes de recursos externos.



---



## 7. Distinción entre compilación y ejecución



El diseño debe separar claramente dos niveles.



### 7.1 Nivel de compilación



El compilador puede realizar operaciones costosas como:



* extraer contornos;

* ajustar parámetros;

* ejecutar optimización numérica;

* probar múltiples familias funcionales;

* componer expresiones;

* podar términos;

* renderizar candidatos;

* medir error;

* comparar costos.



El compilador puede explorar miles de hipótesis siempre que respete sus límites operativos.



### 7.2 Nivel de ejecución



El archivo SIC final debe contener únicamente:



* una expresión pequeña;

* operadores permitidos;

* parámetros finitos;

* un dominio explícito;

* límites de evaluación definidos;

* y una operación gráfica concreta.



El renderer no debe optimizar, descubrir, resolver ni interpretar matemáticas abiertas. Solo debe evaluar una representación funcional previamente validada.



El principio arquitectónico es:



> La inteligencia de descubrimiento pertenece al compilador; la simplicidad de ejecución pertenece al runtime.



---



## 8. Terminología oficial



### 8.1 Componedor Funcional



Subsistema del compilador encargado de construir expresiones funcionales a partir de candidatos simples.



### 8.2 Síntesis funcional



Proceso mediante el cual se selecciona la estructura de una función, sus operadores y sus parámetros.



### 8.3 Ajuste paramétrico



Proceso mediante el cual se estiman los parámetros de una estructura funcional previamente seleccionada.



### 8.4 Familia funcional



Plantilla matemática cerrada cuyos parámetros pueden ajustarse.



Ejemplos:



[

f(x)=ax+b

]



[

f(x)=a\sin(bx+c)+d

]



### 8.5 Expresión funcional



Árbol o grafo acíclico compuesto por nodos permitidos por el perfil.



### 8.6 Campo escalar



Función que asigna un valor escalar a cada punto del dominio:



[

F:D\rightarrow\mathbb{R}

]



### 8.7 Campo de color



Función que asigna un color a cada punto:



[

C:D\rightarrow RGBA

]



### 8.8 Curva paramétrica



Par de funciones evaluadas sobre un parámetro común:



[

\gamma(t)=\big(x(t),y(t)\big)

]



### 8.9 Función implícita



Campo escalar que define una frontera o región mediante una condición:



[

F(x,y)=0

]



o:



[

F(x,y)\leq 0

]



### 8.10 Función de distancia con signo



Campo escalar que aproxima la distancia de un punto a una frontera y distingue interior y exterior por su signo.



### 8.11 Residuo visual



Diferencia entre la región original y la región producida por un candidato funcional.



### 8.12 Presupuesto funcional



Conjunto de límites máximos aplicables a una expresión, su búsqueda y su ejecución.



---



## 9. Modelo formal general



Sea una imagen raster:



[

I:D\rightarrow C

]



y una región:



[

R\subseteq D

]



El sistema busca una descripción funcional (f) perteneciente al lenguaje funcional cerrado (L_F).



La función puede producir:



1. una curva;

2. una máscara;

3. un valor escalar;

4. un color;

5. una distancia;

6. o una combinación de estas salidas.



La reconstrucción local producida por (f) se denota:



[

\hat{I}_f:R\rightarrow C

]



El problema de síntesis consiste en aproximar:



[

f^*=

\arg\min_{f\in L_F}

J(f)

]



sujeto a:



[

\varepsilon(I|_R,\hat{I}_f)\leq \tau_e

]



[

S(f)\leq \tau_s

]



[

C_{\mathrm{render}}(f)\leq \tau_r

]



[

C_{\mathrm{estructura}}(f)\leq \tau_c

]



donde los valores (\tau) son límites del perfil.



En la práctica, el compilador no debe intentar resolver el mínimo global exacto. Debe usar una búsqueda heurística progresiva y acotada.



---



## 10. Tipos de representación funcional



El perfil funcional debe distinguir tres modelos principales.



---



## 10.1 Curvas paramétricas



Una curva paramétrica se define mediante:



[

x=x(t)

]



[

y=y(t)

]



para:



[

t\in[t_0,t_1]

]



Este modelo debe utilizarse para:



* trazos;

* contornos abiertos;

* contornos cerrados;

* ondas;

* espirales;

* arcos;

* formas que no cumplen la prueba de la línea vertical.



Una curva paramétrica debe incluir:



* expresión para (x(t));

* expresión para (y(t));

* dominio de (t);

* color;

* grosor;

* política de muestreo;

* y opcionalmente cierre del trazo.



---



## 10.2 Campos implícitos



Un campo implícito se define como:



[

F(x,y)

]



y una regla de pertenencia, por ejemplo:



[

F(x,y)\leq \kappa

]



Debe utilizarse para:



* regiones cerradas;

* máscaras;

* figuras con huecos;

* uniones;

* intersecciones;

* diferencias;

* contornos de nivel;

* formas definidas por distancia.



Un campo implícito debe incluir:



* expresión escalar;

* región de evaluación;

* umbral;

* modo de relleno o contorno;

* color o campo de color asociado.



---



## 10.3 Campos de color



Un campo de color se define como:



[

C(x,y)=

\big(

R(x,y),

G(x,y),

B(x,y),

A(x,y)

\big)

]



Debe utilizarse para:



* gradientes complejos;

* iluminación regular;

* sombras;

* variaciones cromáticas periódicas;

* texturas matemáticas simples;

* modulación de alfa.



En la versión experimental inicial, puede restringirse a:



* un campo escalar combinado con una paleta o rampa;

* o cuatro componentes escalares independientes, si el perfil lo permite.



---



## 11. Unificación conceptual



Las funciones explícitas del tipo:



[

y=f(x)

]



no necesitan constituir necesariamente una categoría de ejecución separada.



Pueden representarse como una curva paramétrica:



[

x(t)=t

]



[

y(t)=f(t)

]



Esta equivalencia permite reducir el número de mecanismos normativos del renderer.



No obstante, el compilador puede conservar internamente candidatos explícitos porque:



* son más fáciles de ajustar;

* permiten algoritmos especializados;

* tienen parámetros más interpretables;

* y pueden serializarse de forma más compacta en perfiles futuros.



---



## 12. Lenguaje funcional cerrado



El perfil debe definir un lenguaje funcional cerrado (L_F).



Una expresión válida debe construirse únicamente con nodos registrados y versionados.



La forma abstracta inicial puede representarse como:



```text

Expression :=

    Constant

    | InputX

    | InputY

    | InputT

    | Unary(Expression)

    | Binary(Expression, Expression)

    | PrimitiveField(Parameters)

```



No se permite almacenar:



* texto matemático libre;

* código fuente;

* expresiones interpretadas por un parser general;

* bytecode externo;

* scripts;

* callbacks;

* nombres de funciones dinámicos;

* ni extensiones no declaradas.



Cada nodo debe tener:



* identificador numérico;

* aridad fija;

* tipos de entrada;

* tipo de salida;

* semántica exacta;

* costo estimable;

* reglas de validación;

* codificación binaria definida.



---



## 13. Sistema de tipos funcional



El lenguaje funcional debe ser tipado.



Se proponen los siguientes tipos mínimos:



```text

Scalar

Vec2

Color

```



Opcionalmente:



```text

BooleanMask

```



aunque una máscara puede representarse inicialmente como un `Scalar` comparado contra un umbral.



Las reglas de tipado deben impedir expresiones como:



* sumar un color a una coordenada;

* usar un vector donde se espera un escalar;

* aplicar seno directamente a un color;

* comparar estructuras incompatibles.



Toda expresión debe poder validarse estáticamente antes de la ejecución.



---



## 14. Nodos terminales



Los terminales mínimos recomendados son:



### 14.1 `Constant`



Valor escalar finito.



### 14.2 `InputX`



Coordenada horizontal actual.



### 14.3 `InputY`



Coordenada vertical actual.



### 14.4 `InputT`



Parámetro de curva.



### 14.5 `Parameter`



Referencia a un parámetro almacenado en la definición funcional.



### 14.6 `ColorConstant`



Color RGBA resuelto.



Los parámetros no deben buscarse por nombre en runtime. Deben resolverse mediante índices validados.



---



## 15. Operadores escalares mínimos



La gramática inicial puede admitir:



* suma;

* resta;

* multiplicación;

* negación;

* valor absoluto;

* mínimo;

* máximo;

* clamp;

* seno;

* coseno;

* cuadrado;

* raíz segura;

* interpolación lineal;

* smoothstep fijo.



Formalmente:



[

a+b

]



[

a-b

]



[

a\cdot b

]



[

-a

]



[

|a|

]



[

\min(a,b)

]



[

\max(a,b)

]



[

\sin(a)

]



[

\cos(a)

]



[

a^2

]



La división general no debe incluirse inicialmente.



Si se incorpora una operación de división, debe ser una operación segura y normativamente definida:



[

\operatorname{safeDiv}(a,b,\delta)

]



con comportamiento explícito cuando:



[

|b|<\delta

]



Tampoco deben admitirse inicialmente:



* logaritmos;

* potencias reales arbitrarias;

* tangente;

* funciones con singularidades no controladas;

* recursión;

* integrales;

* derivación runtime;

* sumatorias de longitud variable.



---



## 16. Primitivas funcionales geométricas



Para evitar que toda forma tenga que reconstruirse desde operadores elementales, el perfil puede incluir nodos geométricos cerrados.



Se recomiendan inicialmente:



* distancia a círculo;

* distancia a elipse;

* distancia a rectángulo;

* distancia a rectángulo redondeado;

* distancia a segmento;

* distancia a cápsula;

* distancia a línea.



Ejemplo conceptual de círculo:



[

d_c(x,y)=

\sqrt{(x-c_x)^2+(y-c_y)^2}-r

]



Estos nodos deben tratarse como operaciones primitivas normativas, no como código expandido dinámicamente.



Su incorporación tiene varias ventajas:



* menor tamaño;

* mayor estabilidad;

* validación simple;

* ejecución rápida;

* semántica uniforme entre renderizadores.



---



## 17. Composición mediante funciones de distancia



Las funciones de distancia permiten construir formas complejas mediante operadores cerrados.



### 17.1 Unión



[

d_{\cup}(x,y)=\min(d_1(x,y),d_2(x,y))

]



### 17.2 Intersección



[

d_{\cap}(x,y)=\max(d_1(x,y),d_2(x,y))

]



### 17.3 Diferencia



[

d_{\setminus}(x,y)=

\max(d_1(x,y),-d_2(x,y))

]



### 17.4 Borde



Una banda de grosor aproximado (g) puede obtenerse mediante:



[

|d(x,y)|\leq g

]



La combinación de estas operaciones permite describir:



* figuras perforadas;

* uniones suaves o duras;

* máscaras complejas;

* iconografía compuesta;

* contornos compactos.



Las variantes de unión suave no deben añadirse hasta definir exactamente su semántica numérica y costo.



---



## 18. Transformaciones funcionales



Una función puede evaluarse en coordenadas transformadas.



Para una transformación afín (T), puede utilizarse:



[

F_T(p)=F(T^{-1}p)

]



Esto permite reutilizar una misma función bajo:



* traslación;

* escala;

* rotación;

* reflexión, si el perfil la admite.



Las transformaciones pueden aplicarse mediante el estado gráfico existente o mediante nodos funcionales explícitos.



La versión inicial debe evitar duplicar ambos mecanismos sin necesidad.



La política recomendada es:



* usar el estado gráfico SIC para transformaciones globales de la instancia;

* usar transformaciones internas solo cuando formen parte esencial de la composición de la función.



---



## 19. Representación de expresiones



La expresión funcional debe materializarse como un árbol o grafo acíclico dirigido.



### 19.1 Árbol funcional



Cada uso de un nodo contiene su propia copia.



Ventajas:



* serialización simple;

* validación directa.



Desventajas:



* puede repetir subexpresiones.



### 19.2 Grafo funcional



Varias operaciones pueden referenciar un mismo nodo previo.



Ventajas:



* deduplicación;

* menor tamaño;

* menor evaluación repetida.



Desventajas:



* validación más compleja;

* requiere controlar dependencias.



La recomendación inicial es usar una lista de nodos en orden topológico:



```text

Node 0: InputX

Node 1: Parameter[0]

Node 2: Multiply(Node0, Node1)

Node 3: Sin(Node2)

```



Toda referencia debe apuntar únicamente a nodos anteriores.



Esta regla garantiza:



* ausencia de ciclos;

* evaluación finita;

* validación lineal;

* materialización sencilla.



---



## 20. Canonicalización funcional



Antes de emitir una expresión, el compilador debe normalizarla.



La canonicalización puede incluir:



* plegado de constantes;

* eliminación de sumas con cero;

* eliminación de multiplicaciones por uno;

* simplificación de negaciones dobles;

* orden estable de operandos conmutativos;

* deduplicación de subexpresiones;

* eliminación de nodos no utilizados;

* normalización de parámetros;

* cuantización controlada;

* reducción de precisión cuando no aumenta el error fuera del umbral.



Ejemplos:



[

x+0\rightarrow x

]



[

x\cdot1\rightarrow x

]



[

-(-x)\rightarrow x

]



[

\min(x,x)\rightarrow x

]



La canonicalización debe ser determinista. Dos expresiones semánticamente equivalentes bajo las reglas reconocidas deben tender a una forma serial estable.



---



## 21. Componedor Funcional



El **Componedor Funcional** debe implementarse como un subsistema separado dentro de `Sic.Compiler`.



Su responsabilidad es producir candidatos funcionales, no emitirlos automáticamente como solución final.



La arquitectura recomendada es:



```text

Sic.Compiler/

  Functional/

    DomainExtraction

    FunctionFamilyRegistry

    CandidateSeeding

    ParameterFitting

    ExpressionComposition

    ResidualAnalysis

    ComplexityPruning

    FunctionalCanonicalization

    FunctionalCosting

    FunctionalVerification

    FunctionalEmission

```



---



## 22. Flujo general del componedor



El flujo recomendado es:



```text

Región raster

    -> extracción de dominio

    -> clasificación funcional

    -> generación de familias candidatas

    -> ajuste paramétrico

    -> evaluación de residuo

    -> composición progresiva

    -> poda de complejidad

    -> canonicalización

    -> estimación de costo

    -> render de verificación

    -> candidato funcional

```



El candidato funcional debe regresar al conjunto general de candidatos del compilador.



Después competirá contra:



* polígono;

* primitiva geométrica;

* gradiente;

* símbolo;

* patrón;

* representación residual;

* o rechazo.



---



## 23. Extracción del dominio



La síntesis funcional no debe operar ciegamente sobre el PNG completo.



Debe recibir una unidad de análisis identificada por las etapas previas del compilador.



La unidad puede ser:



* un contorno;

* una máscara binaria;

* una región segmentada;

* un campo de alfa;

* una banda de borde;

* un bloque de color;

* un conjunto de puntos;

* una textura local;

* una región residual.



Cada unidad debe acompañarse de:



* bounding box;

* coordenadas locales;

* estadísticas de color;

* máscara;

* muestras;

* nivel de confianza de la segmentación;

* contexto de superposición.



---



## 24. Clasificación funcional preliminar



Antes de ajustar funciones, el componedor debe clasificar la naturaleza aproximada del objetivo.



Clases iniciales sugeridas:



* curva monovaluada;

* curva paramétrica abierta;

* curva paramétrica cerrada;

* región implícita;

* región compatible con distancia;

* campo radial;

* campo periódico;

* campo lineal;

* campo de color separable;

* no apto.



Esta clasificación no necesita ser perfecta. Su función es reducir el espacio de búsqueda.



---



## 25. Registro de familias funcionales



Debe existir un `FunctionFamilyRegistry`.



Cada familia debe declarar:



* identificador;

* tipo de salida;

* cantidad de parámetros;

* rango válido de parámetros;

* costo base;

* método de inicialización;

* método de ajuste;

* reglas de canonicalización;

* restricciones de dominio;

* estimación de estabilidad;

* compatibilidad con perfiles.



Familias iniciales recomendadas:



### Curvas



[

y=a

]



[

y=ax+b

]



[

y=ax^2+bx+c

]



[

y=a\sin(bx+c)+d

]



[

y=a\cos(bx+c)+d

]



### Curvas paramétricas



* círculo;

* elipse;

* arco;

* espiral limitada;

* serie armónica corta.



### Campos



* lineal;

* radial;

* distancia a primitiva;

* combinación booleana de distancias;

* campo sinusoidal 2D;

* producto o suma separable.



El registro debe ser cerrado para cada versión del perfil.



---



## 26. Ajuste paramétrico



El ajuste paramétrico recibe una estructura conocida y busca sus parámetros.



Sea una familia:



[

f(x;\theta)

]



y un conjunto de muestras:



[

Q={q_1,q_2,\dots,q_n}

]



El sistema busca:



[

\theta^*=

\arg\min_{\theta}

E(f,\theta,Q)

]



La función de error dependerá del tipo de representación.



### 26.1 Curvas



Puede utilizarse distancia punto-curva.



### 26.2 Máscaras



Puede utilizarse:



* error de cobertura;

* intersección sobre unión;

* distancia a borde;

* error de clasificación interior/exterior.



### 26.3 Campos de color



Puede utilizarse:



* error absoluto por canal;

* error cuadrático;

* error sobre alfa;

* error perceptual, si el perfil lo incorpora formalmente.



El algoritmo de ajuste debe ser reproducible bajo la misma configuración.



---



## 27. Síntesis de estructura



Cuando una familia simple no explique suficientemente la región, el componedor puede modificar la estructura de la expresión.



Ejemplo progresivo:



[

f_0(x)=a

]



[

f_1(x)=a+bx

]



[

f_2(x)=a+bx+cx^2

]



[

f_3(x)=a+bx+cx^2+d\sin(\omega x+\phi)

]



El crecimiento debe producirse únicamente cuando la mejora marginal lo justifique.



Sea:



[

\Delta E=E(f_k)-E(f_{k+1})

]



y:



[

\Delta S=S(f_{k+1})-S(f_k)

]



La extensión puede aceptarse cuando:



[

\frac{\Delta E}{\Delta S}>\tau_{\mathrm{ganancia}}

]



sujeto también a los límites de render y complejidad.



---



## 28. Estrategia de búsqueda progresiva



La versión inicial debe evitar búsqueda simbólica exhaustiva.



Se recomienda una estrategia por niveles:



### Nivel 0 — Primitivas directas



* constante;

* línea;

* círculo;

* elipse;

* rectángulo;

* gradiente lineal;

* campo radial.



### Nivel 1 — Familias simples



* cuadrática;

* seno;

* coseno;

* distancia a segmento;

* curva paramétrica básica.



### Nivel 2 — Transformaciones



* traslación;

* escala;

* rotación;

* cambio de frecuencia;

* cambio de fase.



### Nivel 3 — Composición binaria



* suma;

* resta;

* mínimo;

* máximo;

* multiplicación limitada.



### Nivel 4 — Corrección residual



Agregar un término de baja amplitud que explique el residuo dominante.



La búsqueda debe detenerse cuando ocurra cualquiera de las siguientes condiciones:



* error aceptable;

* presupuesto agotado;

* mejora marginal insuficiente;

* expresión demasiado grande;

* costo de render excesivo;

* inestabilidad;

* dominio no válido.



---



## 29. Análisis residual



Sea una reconstrucción parcial:



[

\hat{R}_k

]



El residuo es:



[

D_k=R-\hat{R}_k

]



El componedor puede analizar el residuo para determinar si existe estructura adicional.



Ejemplos:



* periodicidad residual;

* sesgo lineal;

* componente radial;

* asimetría;

* detalle local;

* error concentrado en bordes.



Solo debe añadirse una nueva función cuando el residuo muestre una regularidad que pueda representarse compactamente.



El sistema no debe perseguir indefinidamente ruido residual.



---



## 30. Poda de complejidad



Después de construir una expresión candidata, el sistema debe intentar eliminar componentes.



Para cada nodo o subexpresión (g), puede evaluarse:



[

f^{-g}

]



Si la eliminación de (g) produce una degradación menor al umbral:



[

E(f^{-g})-E(f)<\tau_p

]



entonces (g) debe eliminarse.



La poda debe considerar:



* nodos;

* parámetros;

* armónicos;

* transformaciones;

* subexpresiones duplicadas.



El resultado final debe favorecer expresiones pequeñas y explicables.



---



## 31. Competencia entre representaciones



Una solución funcional nunca debe imponerse automáticamente.



Para una misma región, el compilador puede tener candidatos como:



```text

FillPolygonCandidate

BezierCandidate

SymbolCandidate

FunctionalCurveCandidate

ImplicitFieldCandidate

RasterFallbackCandidate

```



Todos deben evaluarse mediante un contrato común:



```text

RepresentationCandidate

  EstimatedSerializedSize

  MeasuredVisualError

  EstimatedRenderCost

  StructuralComplexity

  NumericalRisk

  ProfileCompatibility

```



La selección final debe ser agnóstica respecto al origen del candidato.



---



## 32. Modelo de costo extendido



Se propone la siguiente función:



[

J(c)=

\lambda_s\widehat{S}(c)

+

\lambda_e\widehat{E}(c)

+

\lambda_r\widehat{R}(c)

+

\lambda_c\widehat{C}(c)

+

\lambda_n\widehat{N}(c)

]



donde las magnitudes normalizadas son:



* (\widehat{S}): tamaño serial;

* (\widehat{E}): error visual;

* (\widehat{R}): costo de render;

* (\widehat{C}): complejidad estructural;

* (\widehat{N}): riesgo numérico.



El perfil debe definir pesos distintos según su objetivo.



### Perfil de tamaño



Prioriza:



[

\lambda_s

]



### Perfil de fidelidad



Prioriza:



[

\lambda_e

]



### Perfil runtime



Prioriza:



[

\lambda_r

]



### Perfil conservador



Penaliza fuertemente:



[

\lambda_c,\lambda_n

]



---



## 33. Error visual funcional



El error debe medirse después de rasterizar el candidato mediante la misma máquina o semántica que usará la ejecución real.



Las métricas mínimas pueden incluir:



* error absoluto medio por canal;

* error máximo;

* cobertura del error;

* error sobre alfa;

* error sobre borde;

* intersección sobre unión para máscaras;

* distancia media entre contornos;

* percentil alto de distancia al borde.



Para curvas puede definirse:



[

E_{\mathrm{curva}}=

\frac{1}{n}

\sum_{i=1}^{n}

d(q_i,\gamma)^2

]



Para regiones:



[

E_{\mathrm{máscara}}=

1-

\frac{|M\cap\hat{M}|}{|M\cup\hat{M}|}

]



El perfil debe declarar qué métricas son normativas para aceptar un candidato.



---



## 34. Estabilidad numérica



Una expresión pequeña no debe aceptarse si produce comportamiento numéricamente frágil.



Deben penalizarse o rechazarse:



* parámetros extremadamente grandes;

* frecuencias excesivas;

* cancelaciones severas;

* discontinuidades no justificadas;

* divisores cercanos a cero;

* valores no finitos;

* sensibilidad extrema a cuantización;

* cambios grandes por perturbaciones mínimas del parámetro.



Puede estimarse una sensibilidad:



[

\kappa_f\approx

\frac{|\Delta f|}{|\Delta\theta|}

]



No se exige un cálculo exacto de número de condición, pero sí pruebas prácticas de robustez ante cuantización.



---



## 35. Cuantización de parámetros



Después del ajuste en alta precisión, el compilador debe probar cómo cambia el resultado al serializar los parámetros en la precisión del formato.



El proceso recomendado es:



```text

parámetros de ajuste

    -> cuantización candidata

    -> render cuantizado

    -> medición de error

    -> aceptación o aumento de precisión

```



No debe estimarse la fidelidad únicamente con los valores internos de optimización.



El resultado verificado debe corresponder a los valores realmente emitidos.



---



## 36. Perfil Funcional Experimental



El perfil funcional debe declarar explícitamente:



* nodos permitidos;

* profundidad máxima;

* número máximo de nodos;

* número máximo de parámetros;

* tipos de salida permitidos;

* precisión numérica;

* regiones máximas;

* política de muestreo;

* límites de instrucciones;

* costo máximo estimado;

* operaciones de render admitidas.



Ejemplo conceptual:



```text

FunctionalProfileV01

  MaxNodeCount = 32

  MaxDepth = 8

  MaxParameterCount = 24

  MaxCurveSamples = 4096

  MaxFieldEvaluations = CanvasPixels

  MaxFunctionResources = 256

  AllowTrigonometricNodes = true

  AllowSafeDivision = false

  AllowColorFields = experimental

```



Los valores definitivos deben calibrarse mediante benchmarking.



---



## 37. Presupuestos separados



Deben distinguirse tres presupuestos.



### 37.1 Presupuesto de búsqueda



Limita:



* candidatos explorados;

* iteraciones de optimización;

* tiempo de compilación;

* memoria;

* profundidad de composición.



### 37.2 Presupuesto serial



Limita:



* nodos;

* parámetros;

* bytes;

* recursos funcionales.



### 37.3 Presupuesto de ejecución



Limita:



* evaluaciones;

* muestras;

* píxeles afectados;

* profundidad;

* recursos instanciados;

* operaciones matemáticas.



Un candidato puede ser válido bajo un presupuesto y rechazado bajo otro.



---



## 38. Integración con la ISA



La extensión funcional no debe incorporar una instrucción distinta para cada fórmula matemática.



Se recomienda separar:



1. **definición funcional reutilizable**;

2. **operación gráfica que consume la función**.



Se proponen conceptualmente las siguientes operaciones:



```text

DRAW_PARAMETRIC_CURVE

FILL_IMPLICIT_FIELD

STROKE_IMPLICIT_FIELD

FILL_COLOR_FIELD

```



La función debe almacenarse como un recurso funcional referenciado mediante un identificador.



Esto permite:



* reutilizar una función;

* aplicarle transformaciones;

* separar definición y uso;

* validar recursos antes de ejecutar el stream;

* evitar expresiones grandes repetidas en múltiples instrucciones.



Los nombres y opcodes definitivos deben reservarse en una versión o perfil posterior. No deben introducirse silenciosamente en la ISA base v0.1.



---



## 39. Recurso funcional



Se propone una entidad conceptual:



```text

SicFunctionResource

  FunctionId

  FunctionType

  InputDomain

  OutputType

  Parameters

  Nodes

  Bounds

  EvaluationHints

```



### `FunctionType`



Puede ser:



```text

ScalarField

ParametricCurve

ColorField

SignedDistanceField

```



### `InputDomain`



Puede incluir:



* (x,y);

* (t);

* región;

* intervalo;

* normalización de coordenadas.



### `Bounds`



Delimita el espacio donde la función puede afectar el canvas.



Los bounds deben ser obligatorios siempre que permitan evitar evaluación fuera de regiones útiles.



---



## 40. Serialización propuesta



La extensión puede materializar recursos funcionales mediante un chunk experimental:



```text

FUNC

```



Cada chunk `FUNC` podría contener:



```text

FunctionId: u16

FunctionType: u8

OutputType: u8

Flags: u16

BoundsX: f32

BoundsY: f32

BoundsW: f32

BoundsH: f32

ParameterCount: u16

NodeCount: u16

Parameters[]

Nodes[]

```



Esta estructura es conceptual y no modifica todavía el formato normativo v0.1.



Un perfil que soporte `FUNC` debe:



* declarar versión;

* declarar compatibilidad;

* marcar el chunk como crítico;

* rechazar el archivo en renderizadores que no soporten el perfil;

* validar todos los nodos antes de ejecutar.



---



## 41. Instrucción de curva paramétrica



Conceptualmente:



```text

DRAW_PARAMETRIC_CURVE

  FunctionId

  T0

  T1

  Thickness

  Color

  SamplingPolicy

```



La función referenciada debe producir `Vec2`.



El renderer debe evaluar:



[

\gamma(t)=\big(x(t),y(t)\big)

]



y rasterizar una aproximación poligonal determinista.



---



## 42. Instrucción de campo implícito



Conceptualmente:



```text

FILL_IMPLICIT_FIELD

  FunctionId

  Region

  Threshold

  Color

```



La función referenciada debe producir `Scalar`.



Para cada punto o muestra:



[

F(x,y)\leq\kappa

]



determina la pertenencia a la región.



Para una función de distancia con signo, normalmente:



[

\kappa=0

]



---



## 43. Instrucción de contorno implícito



Conceptualmente:



```text

STROKE_IMPLICIT_FIELD

  FunctionId

  Region

  IsoValue

  Thickness

  Color

```



Puede definirse una banda:



[

|F(x,y)-\kappa|\leq g

]



Sin embargo, esta aproximación solo es geométricamente correcta si la función tiene propiedades compatibles con distancia.



Por ello, el perfil debe distinguir:



* campo escalar general;

* función de distancia con signo.



Un campo escalar general no debe asumir automáticamente semántica métrica.



---



## 44. Instrucción de campo de color



Conceptualmente:



```text

FILL_COLOR_FIELD

  FunctionId

  Region

```



La función debe producir un color válido.



Una variante más simple para el perfil inicial es:



```text

FILL_SCALAR_RAMP

  FunctionId

  Region

  RampId

```



donde la función produce:



[

v\in[0,1]

]



y una rampa convierte (v) en color.



Esta segunda opción es más compacta, más fácil de validar y probablemente más adecuada para una primera implementación.



---



## 45. Política de muestreo de curvas



Una función continua debe materializarse sobre un raster discreto.



La política de muestreo debe ser determinista.



Las opciones posibles son:



* número fijo de muestras;

* paso fijo;

* subdivisión adaptativa acotada;

* tolerancia geométrica fija.



La versión inicial puede usar una subdivisión adaptativa con:



* tolerancia explícita;

* profundidad máxima;

* número máximo de segmentos;

* orden de recorrido fijo.



El algoritmo no puede depender de:



* velocidad del hardware;

* tiempo disponible;

* paralelismo no determinista;

* criterios internos no versionados.



---



## 46. Evaluación de campos



Un campo implícito o de color puede evaluarse por píxel o mediante bloques.



La semántica normativa debe definirse en términos del resultado, no de una optimización específica.



El renderer puede utilizar:



* evaluación directa;

* vectorización;

* SIMD;

* GPU;

* culling por bounds;

* tiles;

* caché.



Siempre que preserve:



* resultado determinista;

* precisión requerida;

* política de muestreo;

* composición alfa;

* clipping.



---



## 47. Antialiasing funcional



El antialiasing de funciones debe tratarse con cautela.



Una primera versión puede utilizar:



* cobertura binaria;

* supersampling fijo;

* estimación mediante distancia cuando la función sea una SDF válida.



No debe permitirse que cada implementación elija arbitrariamente una política visual distinta si eso produce diferencias significativas.



El perfil debe declarar:



* número de muestras;

* patrón de submuestras;

* regla de mezcla;

* redondeo;

* precisión.



---



## 48. Determinismo



Toda evaluación funcional debe depender únicamente de:



* nodos;

* parámetros;

* coordenadas;

* dominio;

* perfil;

* estado gráfico;

* semántica versionada.



No puede depender de:



* reloj;

* hardware;

* librerías matemáticas con comportamiento no controlado;

* semilla implícita;

* orden de hilos;

* datos externos.



Las funciones trigonométricas requieren especial atención.



El perfil debe decidir entre:



1. exigir tolerancia visual entre implementaciones;

2. definir una aproximación matemática normativa;

3. restringir el perfil a un backend de referencia;

4. cuantizar resultados intermedios.



La decisión debe documentarse antes de considerar estable el perfil.



---



## 49. Seguridad



La extensión funcional amplía la superficie de ataque de SIC y debe mantenerse dentro del modelo de seguridad.



Se prohíbe:



* recursión funcional;

* ciclos entre nodos;

* llamadas dinámicas;

* acceso a memoria;

* acceso a archivos;

* acceso a red;

* loops;

* evaluación de texto;

* funciones proporcionadas por plugins dentro del archivo;

* asignación dinámica;

* generación de nuevos nodos en runtime.



Todo recurso debe validarse antes de ejecutarse.



---



## 50. Límites de seguridad funcional



Deben existir límites equivalentes a:



```text

MaxFunctionCount

MaxFunctionNodeCount

MaxFunctionDepth

MaxFunctionParameterCount

MaxFunctionReferenceDepth

MaxCurveSegments

MaxFieldPixelEvaluations

MaxFunctionalInstructionExecutions

MaxFunctionalWorkUnits

```



Puede definirse una unidad abstracta de trabajo:



[

W(f)=

N_{\mathrm{evaluaciones}}

\cdot

C_{\mathrm{nodos}}

]



El runtime debe rechazar o abortar antes de superar:



[

W_{\max}

]



La estimación debe ser conservadora y realizarse antes de la ejecución cuando sea posible.



---



## 51. Fallos funcionales



Se consideran errores fatales:



* nodo desconocido;

* referencia fuera de rango;

* ciclo;

* profundidad excesiva;

* tipo incompatible;

* parámetro no finito;

* dominio inválido;

* bounds inválidos;

* función inexistente;

* salida no finita;

* presupuesto excedido;

* opcode funcional no soportado;

* cantidad de muestras fuera de límites.



No debe existir reparación silenciosa.



---



## 52. Política de valores no finitos



Ninguna operación puede producir de forma válida:



* `NaN`;

* `+Infinity`;

* `-Infinity`.



El perfil debe preferir operaciones totales o seguras.



Cuando una operación pueda salir de dominio, debe:



* estar prohibida;

* usar una variante segura;

* o definir un resultado normativo finito.



Ejemplo:



[

\operatorname{safeSqrt}(x)=\sqrt{\max(x,0)}

]



Esta operación es distinta de una raíz cuadrada general y debe tener su propio identificador semántico.



---



## 53. Integración con el selector de formato



El Sistema de Selección de Formato puede incorporar señales que indiquen potencial funcional.



Se proponen features como:



```text

FunctionalPeriodicityScore

ImplicitShapeScore

ContourSmoothnessScore

RadialStructureScore

SignedDistanceFitScore

FunctionalResidualScore

```



Una imagen con alta estructura funcional puede recibir mayor puntuación para SIC, incluso si no está compuesta por primitivas geométricas convencionales.



Sin embargo, el selector solo debe estimar potencial.



El compilador conserva el derecho de rechazar después del ajuste real.



---



## 54. Integración con la segmentación



La segmentación debe dejar de buscar únicamente regiones compatibles con figuras prefijadas.



Debe poder producir regiones candidatas a:



* ajuste de curva;

* ajuste de campo;

* ajuste de distancia;

* análisis periódico;

* modelado residual.



Cada región puede tener múltiples interpretaciones simultáneas.



Ejemplo:



```text

RegionCandidate

  PolygonLikelihood

  CircleLikelihood

  GradientLikelihood

  FunctionalCurveLikelihood

  ImplicitFieldLikelihood

```



---



## 55. Integración con `PrimitiveFitting`



El componente actual `PrimitiveFitting` puede evolucionar hacia un sistema más general:



```text

RepresentationFitting

  PrimitiveFitting

  CurveFitting

  FunctionalFitting

  FieldFitting

  SymbolFitting

```



El ajuste funcional no debe invadir ni reemplazar el ajuste de primitivas simples.



Un círculo debe seguir emitiéndose como `FILL_CIRCLE` cuando esa opción sea más pequeña y rápida que una expresión de distancia equivalente.



---



## 56. Integración con símbolos



Una función puede convertirse en recurso reutilizable.



Si una misma forma funcional aparece múltiples veces bajo transformaciones distintas, el compilador puede:



1. definir una sola función;

2. instanciarla mediante estado gráfico;

3. variar parámetros permitidos;

4. reutilizar una rampa o estilo.



No obstante, los parámetros variables por instancia deben definirse cuidadosamente.



La versión inicial puede limitar la reutilización a funciones completamente idénticas bajo transformaciones externas.



---



## 57. Parametrización por instancia



Una versión futura puede permitir funciones con parámetros expuestos por instancia.



Ejemplo:



```text

Function: CircleSdf(cx, cy, r)

Instance A: r = 10

Instance B: r = 14

```



Esta capacidad podría reducir tamaño, pero aumenta complejidad de:



* validación;

* serialización;

* costo;

* caché;

* equivalencia;

* seguridad.



Por ello, no debe formar parte obligatoria del primer perfil funcional.



---



## 58. Representación híbrida por región



Una región no necesita representarse completamente mediante una función.



Puede utilizarse:



[

R=

R_{\mathrm{funcional}}

+

R_{\mathrm{residual}}

]



Por ejemplo:



* una función describe la forma principal;

* un polígono corrige una irregularidad;

* un símbolo añade detalle;

* un pequeño bloque raster residual conserva microtextura.



Esta arquitectura híbrida puede ser más efectiva que forzar toda la región a una única familia.



Sin embargo, cualquier fallback raster requeriría una extensión formal adicional del ecosistema SIC y no debe asumirse como existente en v0.1.



---



## 59. Modos del componedor



### 59.1 Modo conservador



Solo acepta:



* familias simples;

* expresiones pequeñas;

* mejora clara de tamaño;

* error bajo;

* alta estabilidad.



### 59.2 Modo equilibrado



Permite composición limitada y corrección residual funcional.



### 59.3 Modo exploratorio



Amplía:



* profundidad;

* familias;

* iteraciones;

* tiempo de búsqueda.



Este modo es útil para investigación, pero no debe ser el predeterminado en producción.



### 59.4 Modo exacto



Solo acepta representaciones que cumplan igualdad o tolerancia exacta definida por el perfil.



En la práctica, será poco común para funciones continuas obtenidas desde raster, salvo casos generados originalmente por reglas equivalentes.



---



## 60. Reporte del componedor



Cada intento debe producir un reporte estructurado.



Campos sugeridos:



```text

RegionId

FunctionalAttempted

FunctionalClass

FamiliesEvaluated

CandidatesGenerated

CandidatesPruned

BestExpressionNodeCount

BestExpressionDepth

ParameterCount

FitIterations

SearchTimeMs

SerializedSizeEstimate

RenderCostEstimate

VisualError

ContourError

AlphaError

NumericalRisk

Accepted

RejectReason

CompetingCandidateType

```



El reporte debe permitir explicar por qué una función fue:



* elegida;

* descartada;

* simplificada;

* o reemplazada por otra representación.



---



## 61. Métricas específicas



Además de las métricas generales de SIC, deben medirse:



### Compilación



* `FunctionalSearchTimeMs`

* `FunctionalCandidatesEvaluated`

* `ParameterFitIterations`

* `ExpressionNodesBeforePruning`

* `ExpressionNodesAfterPruning`



### Representación



* `FunctionResourceCount`

* `FunctionalInstructionCount`

* `FunctionParameterBytes`

* `FunctionNodeBytes`

* `FunctionalSizeSavingsVsPolygon`



### Render



* `FunctionEvaluations`

* `AverageNodesPerEvaluation`

* `CurveSegmentCount`

* `FieldPixelsEvaluated`

* `FunctionalRenderTimeMs`



### Calidad



* `MeanContourDistance`

* `MaxContourDistance`

* `MaskIoU`

* `FunctionalResidualError`

* `QuantizationErrorDelta`



---



## 62. Benchmarking comparativo



Cada caso funcional debe compararse al menos contra:



* mejor primitiva simple;

* polígono simplificado;

* curva convencional, si existe;

* PNG original;

* programa SIC sin perfil funcional.



Ejemplo de tabla:



| Representación | Bytes | Error |   Render |  Complejidad |

| -------------- | ----: | ----: | -------: | -----------: |

| Polígono       |  2100 |  0.20 |     bajo | 256 vértices |

| Bézier         |   220 |  0.80 |     bajo |  8 segmentos |

| Seno           |    44 |  1.40 | muy bajo |    1 término |

| Seno compuesto |    68 |  0.45 |     bajo |   2 términos |



La función solo demuestra valor si mejora el frente de Pareto de las soluciones existentes.



---



## 63. Casos mínimos de prueba



### Caso A — Línea inclinada



Objetivo:



* ajustar una función lineal;

* comprobar que compite contra una primitiva equivalente;

* verificar que no se emite si existe una instrucción más compacta.



### Caso B — Onda sinusoidal



Objetivo:



* detectar periodicidad;

* ajustar amplitud, frecuencia, fase y desplazamiento;

* comparar contra polígono.



### Caso C — Círculo



Objetivo:



* detectar que `FILL_CIRCLE` es preferible a una función implícita general.



### Caso D — Forma perforada



Objetivo:



* componer diferencia entre dos campos de distancia;

* comparar contra polígono con hueco.



### Caso E — Contorno paramétrico cerrado



Objetivo:



* ajustar (x(t),y(t));

* verificar cierre;

* medir error de borde.



### Caso F — Gradiente radial modificado



Objetivo:



* probar campo escalar más rampa;

* comparar contra `FILL_RADIAL_GRADIENT`.



### Caso G — Textura periódica



Objetivo:



* ajustar campo sinusoidal 2D;

* verificar costo de evaluación.



### Caso H — Región irregular



Objetivo:



* comprobar rechazo funcional;

* seleccionar polígono u otra representación.



### Caso I — Fotografía



Objetivo:



* evitar que el componedor intente una búsqueda costosa innecesaria.



### Caso J — Expresión maliciosa



Objetivo:



* comprobar límites de nodos, referencias y profundidad.



---



## 64. Criterios de aceptación temprana



El perfil funcional puede considerarse técnicamente viable si:



1. produce recursos válidos y deterministas;

2. ajusta correctamente familias simples;

3. reduce tamaño frente a polígonos en casos periódicos o matemáticamente regulares;

4. mantiene tiempos de render razonables;

5. rechaza regiones no aptas;

6. evita expresiones inestables;

7. conserva compatibilidad arquitectónica con el resto de SIC;

8. genera reportes reproducibles;

9. no requiere ejecución arbitraria;

10. puede desactivarse sin afectar el perfil mínimo.



---



## 65. Criterios de fracaso



Se considerarían señales negativas:



* búsqueda funcional excesivamente lenta;

* expresiones mayores que los polígonos sustituidos;

* diferencias visuales difíciles de controlar;

* alta divergencia entre renderizadores;

* uso frecuente de funciones complejas para casos simples;

* inestabilidad por cuantización;

* dificultad para limitar el costo de campos;

* incorporación accidental de capacidades de programación general;

* bajo porcentaje de casos donde la extensión mejora el frente costo-calidad.



---



## 66. Estrategia de implementación



### Fase 1 — Ajuste funcional fuera del formato



Construir un prototipo que:



* reciba puntos;

* ajuste línea, cuadrática y seno;

* produzca una expresión interna;

* renderice la curva;

* compare error y tamaño estimado.



Todavía no modifica la ISA ni el formato.



### Fase 2 — Campos de distancia internos



Implementar:



* círculo;

* rectángulo;

* segmento;

* unión;

* intersección;

* diferencia.



Comparar contra polígonos.



### Fase 3 — IR funcional



Crear contratos internos:



```text

FunctionalExpression

FunctionalNode

FunctionalParameter

FunctionalCandidate

```



### Fase 4 — Componedor progresivo



Añadir:



* registro de familias;

* residual;

* crecimiento;

* poda;

* canonicalización.



### Fase 5 — Renderer experimental



Construir un backend funcional separado, sin alterar aún el renderer estable.



### Fase 6 — Perfil serial experimental



Definir formalmente:



* chunk;

* nodos;

* opcodes;

* validación;

* límites.



### Fase 7 — Benchmarking



Comparar:



* tamaño;

* error;

* compilación;

* render;

* memoria.



### Fase 8 — Decisión de incorporación



Solo después de los benchmarks debe decidirse si el perfil:



* se integra al estándar;

* permanece experimental;

* se reduce;

* o se descarta.



---



## 67. Arquitectura física recomendada



```text

Sic.Compiler/

  Functional/

    Models/

      FunctionalExpression

      FunctionalNode

      FunctionalParameter

      FunctionalCandidate



    Extraction/

      ContourExtractor

      MaskExtractor

      FieldSampler



    Families/

      FunctionFamilyRegistry

      LinearFamily

      QuadraticFamily

      SinusoidalFamily

      ParametricCircleFamily

      SignedDistanceFamilies



    Fitting/

      ParameterInitializer

      ParameterOptimizer

      FitEvaluator



    Composition/

      ExpressionComposer

      ResidualAnalyzer

      CandidateExpander

      ComplexityPruner



    Verification/

      FunctionalRasterVerifier

      QuantizationVerifier

      StabilityAnalyzer



    Costing/

      FunctionalSizeEstimator

      FunctionalRenderEstimator

      FunctionalCostModel



    Emission/

      FunctionalCanonicalizer

      FunctionalIrEmitter

```



El runtime experimental puede organizarse como:



```text

Sic.Runtime.Functional/

  FunctionalValidator

  FunctionalEvaluator

  FunctionalExecutionBudget

```



Y el renderer como:



```text

Sic.Rendering.Functional/

  ParametricCurveRasterizer

  ImplicitFieldRasterizer

  ScalarRampRasterizer

```



---



## 68. Contratos conceptuales



```text

FunctionalExpression

  Id

  Kind

  Nodes

  Parameters

  Bounds

  Complexity

```



```text

FunctionalNode

  Opcode

  InputA

  InputB

  Payload

  OutputType

```



```text

FunctionalCandidate

  Expression

  Region

  EstimatedSize

  MeasuredError

  EstimatedRenderCost

  NumericalRisk

  Score

```



```text

FunctionalSynthesisProfile

  AllowedFamilies

  AllowedNodes

  SearchLimits

  SerializationLimits

  ExecutionLimits

  ErrorThresholds

  CostWeights

```



---



## 69. Principio de especialización honesta



La existencia de un componedor funcional no implica que toda imagen tenga una función compacta útil.



En un sentido trivial, cualquier raster finito puede interpolarse mediante alguna construcción matemática suficientemente compleja. Eso no significa que dicha construcción sea una buena representación.



El criterio de SIC no es:



> “¿Existe alguna función que reproduzca estos píxeles?”



El criterio correcto es:



> “¿Existe una función pequeña, estable, barata y estructuralmente significativa que reproduzca esta región mejor que las alternativas disponibles?”



Una función gigantesca que codifique implícitamente cada píxel no constituye una victoria del paradigma.



---



## 70. Consecuencia conceptual para SIC



Con esta extensión, la jerarquía descriptiva de SIC puede expresarse así:



```text

píxel

    -> región

    -> primitiva

    -> símbolo

    -> patrón

    -> función

    -> composición funcional

    -> programa SIC

```



Esto amplía el proyecto desde una representación basada principalmente en objetos gráficos hacia una representación capaz de capturar también **leyes visuales**.



SIC no solo podría decir:



> dibuja un círculo.



También podría decir:



> evalúa esta ley espacial cerrada y rellena la región que satisface su condición.



Y el compilador no solo preguntaría:



> ¿qué figura se parece a estos píxeles?



También preguntaría:



> ¿qué regla compacta explica esta estructura visual?



---



## 71. Conclusión general



El Sistema de Síntesis y Composición Funcional constituye una extensión coherente y potencialmente poderosa para SIC.



Su valor se encuentra en ampliar el espacio de representaciones disponibles sin abandonar los principios originales del proyecto.



El componedor debe poder:



* extraer estructura;

* ajustar funciones;

* componer expresiones;

* analizar residuos;

* podar complejidad;

* verificar cuantización;

* comparar candidatos;

* y rechazar soluciones deficientes.



El perfil funcional debe poder:



* almacenar expresiones cerradas;

* validarlas estáticamente;

* evaluarlas de forma finita;

* imponer presupuestos;

* producir resultados deterministas;

* y coexistir con la ISA existente.



La regla final del sistema debe ser:



> Una función no debe emitirse porque pueda aproximar una imagen, sino porque constituye una descripción SIC más compacta, fiel, estable y ejecutable que las representaciones alternativas.



De esta forma, SIC puede evolucionar de un sistema de primitivas estructuradas a un sistema más amplio de **descripción visual generativa acotada**, manteniendo la seguridad, la honestidad técnica y la especialización que definen al proyecto.



---



## 72. Resumen ejecutivo



El Sistema de Síntesis y Composición Funcional extiende el compilador PNG → SIC con un módulo capaz de ajustar y componer funciones matemáticas a partir de regiones, contornos y campos visuales.



La extensión propone:



* curvas paramétricas;

* campos implícitos;

* funciones de distancia;

* campos escalares;

* campos de color;

* y una gramática funcional cerrada.



El compilador busca expresiones mediante heurísticas acotadas, ajusta parámetros, analiza residuos, poda complejidad y compara las soluciones contra primitivas convencionales.



El archivo SIC no almacena código libre. Almacena recursos funcionales tipados, pequeños, versionados y validados.



La extensión se mantiene fuera del Perfil Mínimo Implementable y debe desarrollarse inicialmente como un perfil experimental sujeto a benchmarking.



Su hipótesis central es que determinadas estructuras visuales pueden explicarse de manera más compacta mediante leyes matemáticas que mediante listas de vértices, primitivas repetidas o datos raster explícitos.
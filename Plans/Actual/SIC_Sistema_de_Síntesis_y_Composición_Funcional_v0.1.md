> **PLAN HISTÓRICO REEMPLAZADO (2026-08-09):** ADR-0003 retiró Gate 5 y la separación funcional. No es un plan vigente. El plan ejecutable actual es [`Docs/Future/SIC_Plan_de_Implementacion.md`](../../Docs/Future/SIC_Plan_de_Implementacion.md).

# SIC — Diseño físico del Sistema de Síntesis y Composición Funcional v0.1

**Estado:** Cerrado como laboratorio experimental; Gate 5 `mantener experimental`
**Nombre oficial del proyecto:** SIC — *Sucesión Image Codec*
**Versión del documento:** 0.2
**Código de referencia:** rama actual, .NET 8, SIC Exact Core v0.1
**Última revisión:** 2026-08-03
**Dictamen:** implementar como laboratorio opt-in; no modificar todavía el formato estable

**Decisión final (2026-08-03):** no se autoriza perfil serial ni integración opt-in porque los Gates 1–4 no cuentan con evidencia ejecutada suficiente y Gate 3 todavía usa bytes estimados. Véanse `Docs/Decisions/ADR-0001-functional-profile-disposition.md` y `benchmarks/reports/decisions/2026-08-03-functional-gate-5.md`.

## 1. Objetivo y resultado esperado

Este documento convierte la propuesta funcional en un diseño físico ejecutable sobre el repositorio actual. El resultado buscado es comprobar, con artefactos cuantizados y métricas reproducibles, si una expresión matemática cerrada puede representar ciertas regiones con mejor relación entre bytes, fidelidad y trabajo que el mejor candidato SIC convencional.

La implementación queda dividida en **cinco tandas incrementales**. Cada tanda debe:

1. compilar y probarse de forma independiente;
2. preservar todos los contratos de SIC Exact Core v0.1;
3. entregar datos suficientes para aceptar o cancelar la tanda siguiente;
4. mantener desactivado el experimento en la CLI y el selector estables, salvo activación explícita;
5. evitar que resultados aproximados sean etiquetados como exactos.

El objetivo inmediato **no** es emitir `FUNC`. Primero se construirá un vertical slice interno y falsable. La extensión serial solo podrá diseñarse en la quinta tanda si los cuatro gates anteriores se cumplen.

## 2. Línea base que condiciona el diseño

El diseño parte de estas realidades del código, no de una arquitectura hipotética:

- `ISicCandidateSource` produce uno o varios `SicCandidateProposal`, y cada propuesta sigue siendo un `SicProgram` completo.
- `SicRasterCompiler` impone nombres de estrategia únicos y `SicCompilationLimits.MaximumCandidateCount`; no ofrece composición regional.
- `SicExactCandidateEvaluator` serializa, recarga, valida, renderiza y compara RGBA8. Una diferencia de un píxel rechaza el candidato.
- `SicSmallestExactCandidatePolicy` solo admite candidatos exactos y elige el menor artefacto serializado.
- `SicProgram` solo contiene instrucciones, metadatos, símbolos, paleta y patrones. No existe tabla funcional.
- `SicConstants` congela magic, versión 0.1, flags y límites operativos; no existe negociación de perfil funcional.
- `SicImage` es el raster canónico RGBA8 y aplica composición `source-over`.
- `SicFormatSelector` toma la decisión final con tamaños medidos de SIC, PNG y WebP lossless.
- `SicBenchmarkRunner` ya mide tamaño, fidelidad, tiempo, asignaciones, throughput y hashes, pero no trabajo funcional determinista.
- `SIC.Core.FSharp` ya implementa el núcleo semántico interno de Exact Core mediante una DU encapsulada, reglas puras, mapeo explícito desde/hacia `SIC.Contracts` y normalización defensiva.
- `SIC.Runtime` consume `SIC.Core.FSharp` únicamente mediante `SemanticProgramNormalizer`; la DU y el mapper no forman parte de la API pública C#.

Consecuencia: las tandas 1–4 no cambiarán `SIC.Contracts`, `SIC.Core.FSharp`, `SIC.Format`, `SIC.Validation`, `SIC.Runtime`, `SIC.Rendering` ni los bytes de Exact Core. La funcionalidad vivirá en proyectos experimentales separados y repetirá la misma frontera arquitectónica: contratos interoperables en C# y semántica rica encapsulada en F#. El experimento no ampliará la DU de Exact Core con nodos funcionales.

## 3. Decisiones cerradas para el MVP

### 3.1 Alcance positivo

El MVP investigará únicamente:

- ajuste de campos implícitos de línea y curva cuadrática;
- SDF de círculo, rectángulo y segmento;
- unión, intersección y diferencia binarias duras;
- expresiones escalares en el MVP y `Vec2` únicamente cuando la tanda 4 incorpore curvas paramétricas;
- constantes y parámetros `float32` finitos;
- cobertura binaria primero y antialiasing fijo después;
- regiones rectangulares y máscaras binarias deterministas;
- perfiles `Exact` y `BoundedLossy` explícitamente separados;
- cuantización dentro del bucle de evaluación;
- límites por unidades de trabajo, nodos, profundidad, candidatos e iteraciones.

### 3.2 Fuera de alcance hasta superar el MVP

No se implementarán inicialmente:

- seno, coseno, potencia, ruido ni trascendentales normativos;
- campos de color funcionales;
- smooth union, recursión, ciclos o referencias futuras;
- búsqueda genética, aleatoria sin semilla o limitada por reloj;
- parametrización de funciones desde símbolos;
- residual raster embebido;
- SIMD/GPU como semántica alternativa;
- `FUNC`, nuevos opcodes, flags o cambios de versión en el formato 0.1;
- incorporación automática al selector o a `sic compile`.

### 3.3 Convenciones iniciales

- Las coordenadas son las de canvas SIC; el centro del píxel `(x,y)` es `(x + 0.5f, y + 0.5f)`.
- Los bounds son una **región explícita de evaluación**, intersectada con canvas y clip; no son una afirmación matemática sobre el soporte de la función.
- Todos los nodos se evalúan en orden topológico sobre `float` y cada resultado debe ser finito.
- Un parámetro se cuantiza antes del render de verificación y antes de calcular bytes estimados.
- Los límites algorítmicos son conteos deterministas. El tiempo de pared solo puede actuar como cancelación externa.
- La decisión se hace primero por restricciones duras, luego por dominancia de Pareto; un score ponderado nunca oculta las métricas crudas.

Estas convenciones son de laboratorio. La tanda 4 deberá convertirlas en semántica reproducible y la tanda 5 decidir si son aptas para interoperabilidad.

## 4. Arquitectura física objetivo

### 4.1 Proyectos nuevos

```text
src/
  SIC.Functional.Contracts/
    SIC.Functional.Contracts.csproj
    Expressions/
      FunctionalExpression.cs
      FunctionalNode.cs
      FunctionalOpcode.cs
      FunctionalValueType.cs
    Geometry/
      FunctionalBounds.cs
      FunctionalRegion.cs
    Profiles/
      FunctionalSynthesisProfile.cs
      FunctionalSearchLimits.cs
      FunctionalNumericPolicy.cs
      FunctionalQualityPolicy.cs
      FunctionalCostPolicy.cs
    Results/
      FunctionalCandidate.cs
      FunctionalCandidateMetrics.cs
      FunctionalErrorVector.cs
      FunctionalWorkEstimate.cs
      FunctionalCompilationResult.cs

  SIC.Functional.Core.FSharp/
    SIC.Functional.Core.FSharp.fsproj
    Domain/
      FunctionalSemantics.fs
      FunctionalRules.fs
    IR/
      FunctionalContractMapping.fs
      FunctionalCanonicalForm.fs
      CompiledFunctionalExpression.fs
    Services/
      FunctionalProgramValidator.fs
      FunctionalCanonicalizer.fs
      FunctionalExpressionCompiler.fs
      FunctionalRenderWorkCounter.fs
      FunctionalEvaluator.fs

  SIC.Functional.Rendering/
    SIC.Functional.Rendering.csproj
    FunctionalRasterizer.cs
    FunctionalCoveragePolicy.cs

  SIC.Functional.Synthesis/
    SIC.Functional.Synthesis.csproj
    Analysis/
      FunctionalRegionExtractor.cs
      FunctionalContourExtractor.cs
    Families/
      IFunctionalFamily.cs
      LineFamily.cs
      QuadraticCurveFamily.cs
      CircleSdfFamily.cs
      RectangleSdfFamily.cs
      SegmentSdfFamily.cs
    Fitting/
      FunctionalFitContext.cs
      FunctionalFitResult.cs
      BoundedParameterOptimizer.cs
      FunctionalQuantizer.cs
    Composition/
      FunctionalCandidateComposer.cs
      FunctionalCandidatePruner.cs
    Cost/
      FunctionalCostEvaluator.cs
      FunctionalParetoFrontier.cs
    FunctionalSynthesisEngine.cs

  SIC.Functional.Benchmarking/
    SIC.Functional.Benchmarking.csproj
    FunctionalBenchmarkRunner.cs
    FunctionalBenchmarkResult.cs
```

```text
tests/
  SIC.Functional.Contracts.Tests/
  SIC.Functional.Core.Tests/
  SIC.Functional.Rendering.Tests/
  SIC.Functional.Synthesis.Tests/
  SIC.Functional.Integration.Tests/
```

Los nombres anteriores constituyen el mapa físico previsto; no obligan a crear archivos vacíos antes de que una tanda los necesite.

### 4.2 Dependencias permitidas

```text
SIC.Functional.Contracts
  -> SIC.Contracts

SIC.Functional.Core.FSharp
  -> SIC.Functional.Contracts

SIC.Functional.Rendering
  -> SIC.Functional.Contracts
  -> SIC.Functional.Core.FSharp
  -> SIC.Rendering

SIC.Functional.Synthesis
  -> SIC.Functional.Contracts
  -> SIC.Functional.Core.FSharp
  -> SIC.Functional.Rendering
  -> SIC.Rendering

SIC.Functional.Benchmarking
  -> SIC.Functional.Contracts
  -> SIC.Functional.Core.FSharp
  -> SIC.Functional.Synthesis
  -> SIC.Functional.Rendering
  -> SIC.Compiler / SIC.Benchmarking (solo para baselines)
```

Reglas:

- Ningún proyecto estable depende de un proyecto `SIC.Functional.*` en las tandas 1–4.
- `Contracts` no depende de synthesis, renderer, formato ni runtime.
- `SIC.Functional.Contracts` contiene exclusivamente la frontera pública C#; no expone DU, `FSharpOption`, `FSharpResult`, listas F# ni funciones curried.
- `SIC.Functional.Core.FSharp` depende de los contratos funcionales, nunca al revés. Su DU, forma canónica y mapper son internos; solo expone servicios nominales y acotados consumibles desde C#.
- `SIC.Core.FSharp` permanece reservado a Exact Core. No debe convertirse en un proyecto contenedor genérico ni depender de `SIC.Functional.*`.
- Synthesis no conoce bytes `FUNC` ni opcodes SIC futuros.
- El evaluator y rasterizador no realizan fitting ni búsqueda.
- Las optimizaciones no pueden cambiar la salida definida por el rasterizador de referencia.
- No se mueve `SicImage` en este plan: se reutiliza para minimizar refactors. Si esa dependencia resulta problemática, se propondrá por separado.

### 4.3 Integración con la solución

Cada proyecto creado se añadirá a `SIC.sln`. En los `.fsproj`, el orden de `<Compile Include>` deberá respetar explícitamente dominio → IR → servicios. Los tests usarán el `tests/Directory.Build.props` vigente y probarán el núcleo F# a través de sus servicios públicos, sin hacer pública la DU mediante `InternalsVisibleTo`. No se añadirán paquetes externos salvo decisión documentada: el primer optimizer debe implementarse con BCL y límites explícitos para conservar auditabilidad y reproducibilidad.

## 5. Contratos físicos

Las firmas siguientes fijan responsabilidades; podrán ajustarse de forma compatible durante su tanda, pero no fusionar capas.

### 5.1 Contrato C# inmutable y representación semántica F#

Los tipos C# de esta sección constituyen el contrato interoperable, no la representación semántica de ejecución. Replican deliberadamente el patrón ya implementado por `SIC.Contracts` + `SIC.Core.FSharp`: datos públicos nominales y fáciles de serializar en C#, con una DU F# interna como fuente de verdad para aridad, tipos, canonicalización y evaluación.

```csharp
public enum FunctionalValueType : byte { Scalar, Vec2 }

public enum FunctionalOpcode : byte
{
    Constant, InputX, InputY, InputT, Parameter,
    Add, Subtract, Multiply, Minimum, Maximum, Absolute,
    MakeVec2, CircleSdf, RectangleSdf, SegmentSdf
}

public sealed record FunctionalNode(
    FunctionalOpcode Opcode,
    FunctionalValueType OutputType,
    ImmutableArray<ushort> Inputs,
    float Immediate = 0);

public sealed class FunctionalExpression
{
    private FunctionalExpression(
        ImmutableArray<FunctionalNode> nodes,
        ImmutableArray<float> parameters,
        ushort rootNode,
        FunctionalValueType outputType,
        FunctionalBounds evaluationBounds) { /* asignación */ }

    public ImmutableArray<FunctionalNode> Nodes { get; }
    public ImmutableArray<float> Parameters { get; }
    public ushort RootNode { get; }
    public FunctionalValueType OutputType { get; }
    public FunctionalBounds EvaluationBounds { get; }

    public static FunctionalExpression CreateValidated(
        IEnumerable<FunctionalNode> nodes,
        IEnumerable<float> parameters,
        ushort rootNode,
        FunctionalValueType outputType,
        FunctionalBounds evaluationBounds,
        FunctionalSearchLimits limits) { /* copia + validación */ }
}
```

Invariantes verificadas al construir/canonicalizar:

- al menos un nodo y `RootNode` válido;
- cada input referencia un índice menor al nodo consumidor;
- aridad y tipos corresponden al opcode;
- parámetros e inmediatos son finitos;
- profundidad, nodos, parámetros y fan-out respetan el perfil;
- ninguna propiedad de complejidad aportada por el productor se considera confiable: se deriva del DAG.

`CreateValidated` materializa y copia `nodes`, cada colección `Inputs` y `parameters` a `ImmutableArray`; nunca conserva una lista suministrada por el productor. Toda transformación crea una expresión nueva por la misma fábrica. Así, el DAG validado no puede cambiar después de calcular tipos, hash o presupuesto. Los valores de estilo y regiones aplicables siguen la misma regla de copia defensiva.

La fábrica comprueba invariantes de frontera (nulos, conteos, índices representables y copias defensivas), pero delega las reglas semánticas al servicio público nominal `FunctionalExpressionCompiler` de `SIC.Functional.Core.FSharp`. Este realiza el mapeo explícito a una DU interna, deriva tipos/profundidad/trabajo y canonicaliza. Un fallo vuelve como un `FunctionalCompilationResult` definido en C#; nunca cruza la frontera como `FSharpResult`, excepción de pattern matching o caso de la DU.

El resultado correcto contiene un `CompiledFunctionalExpression` opaco: una clase nominal consumible desde C# que no expone casos F#, nodos mutables ni almacenamiento interno. `FunctionalEvaluator` vive en el núcleo F# y acepta exclusivamente ese handle compilado; de esta forma ningún DAG se interpreta o rasteriza antes de atravesar el mapper y la validación semántica. Los contratos inválidos permanecen fuera de la DU, igual que en la normalización actual de Exact Core.

`FunctionalExpression` no se incorporará a `SicProgram` antes de la tanda 5.

### 5.2 Región y candidato

```csharp
public readonly record struct FunctionalBounds(int X, int Y, int Width, int Height);

public sealed class FunctionalRegion
{
    private readonly ImmutableArray<byte> _coverageMask;
    public string Id { get; }
    public FunctionalBounds Bounds { get; }
    public ReadOnlySpan<byte> CoverageMask => _coverageMask.AsSpan();
    public static FunctionalRegion Create(
        string id, FunctionalBounds bounds, ReadOnlySpan<byte> coverageMask)
        => throw new NotImplementedException(); // valida y copia
}

public enum FunctionalApplicationMode : byte { FillMask, StrokeCurve }
public enum FunctionalFillRule : byte { NonZero, EvenOdd }

public sealed class FunctionalApplication
{
    public FunctionalApplicationMode Mode { get; }
    public SicColor Color { get; }
    public float StrokeWidth { get; }
    public FunctionalFillRule FillRule { get; }

    public static FunctionalApplication Create(
        FunctionalApplicationMode mode, SicColor color,
        float strokeWidth, FunctionalFillRule fillRule)
        => throw new NotImplementedException(); // valida y crea valor inmutable
}

public sealed record FunctionalCandidate(
    string Family,
    FunctionalRegion Region,
    FunctionalExpression Expression,
    FunctionalExpression QuantizedExpression,
    FunctionalApplication Application,
    FunctionalCandidateMetrics Metrics,
    ImmutableArray<string> RejectionReasons);
```

La máscara usa un byte por píxel (`0` o `255`) durante el laboratorio. `Create` valida `Width * Height` con aritmética comprobada y copia el span; ningún productor conserva acceso mutable al almacenamiento. `Id` se deriva de orden de exploración y geometría, nunca de GUID ni reloj. `FunctionalApplication` contiene todo el estado necesario para reproducir el candidato: modo, RGBA, grosor y fill rule. La aplicación participa en validación, canonicalización, hash y coste; `StrokeWidth` debe ser finito y solo puede ser distinto de cero en `StrokeCurve`.

### 5.3 Calidad, coste y trabajo

```csharp
public sealed record FunctionalErrorVector(
    long DifferentPixels,
    double DifferentPixelRatio,
    double MeanAbsoluteChannelError,
    byte MaximumChannelError,
    double CoverageError,
    double BoundaryError);

public sealed record FunctionalCompileWork(
    ulong ExtractionUnits,
    ulong FittingUnits,
    ulong QuantizationUnits,
    ulong CanonicalizationUnits,
    ulong CompositionUnits,
    ulong TotalUnits);

public sealed record FunctionalRenderWork(
    ulong StaticUnits,
    ulong DynamicUnits,
    int EvaluatedSamples,
    int EvaluatedNodes);

public sealed record FunctionalCandidateMetrics(
    int EstimatedBytes,
    FunctionalArtifactScope EstimateScope,
    FunctionalErrorVector Error,
    FunctionalCompileWork CompileWork,
    FunctionalRenderWork RenderWork,
    int SearchIterations,
    int ExploredCandidates,
    int PrunedCandidates,
    TimeSpan ObservedElapsed);
```

`ObservedElapsed` es diagnóstica y no participa en decisiones deterministas. `CompileWork` cobra extracción, intentos de fitting, cuantización, canonicalización y composición con pesos enteros versionados por operación; `RenderWork` separa la cota estática del conteo ejecutado. La estimación estática de render debe ser mayor o igual al trabajo dinámico. `EstimateScope` distingue `RegionalPayload`, `SingleRegionFullCanvas` y `ComposedFullCanvas`; nunca se comparan tamaños con scopes diferentes. Todo producto/suma de conteos usa aritmética checked o saturación explícita a rechazo.

### 5.4 Perfiles y límites

`FunctionalSynthesisProfile` agrupa objetos inmutables y validados:

- `FunctionalSearchLimits`: máximo de regiones, familias por región, candidatos, iteraciones, nodos, profundidad y parámetros;
- `FunctionalNumericPolicy`: cuantización, dominios totales y regla ante no finitos;
- `FunctionalQualityPolicy`: `Exact` o `BoundedLossy` y umbrales por métrica;
- `FunctionalCostPolicy`: restricciones máximas, Pareto y desempate estable;
- lista cerrada y ordenada de familias habilitadas.

Se proporcionarán fábricas `ConservativeExact()` y `ConservativeLossy()`; no habrá defaults implícitos dispersos.

### 5.5 Familias y fitting

```csharp
public interface IFunctionalFamily
{
    string Name { get; }
    FunctionalFitResult Fit(FunctionalFitContext context);
}

public sealed class FunctionalRasterSnapshot
{
    private readonly ImmutableArray<byte> _rgba;
    public uint Width { get; }
    public uint Height { get; }
    public ReadOnlySpan<byte> Pixels => _rgba.AsSpan();
    public static FunctionalRasterSnapshot CopyFrom(SicImage source)
        => throw new NotImplementedException(); // valida dimensiones y copia RGBA8
}

public sealed record FunctionalFitContext(
    FunctionalRegion Region,
    FunctionalRasterSnapshot Source,
    FunctionalSynthesisProfile Profile,
    FunctionalCompileWorkCounter WorkCounter,
    CancellationToken CancellationToken);
```

`FunctionalSynthesisEngine` crea un único `FunctionalRasterSnapshot` al entrar y tanto las familias como las métricas solo reciben esa vista de lectura. Nadie fuera del snapshot obtiene el arreglo propietario; `SicImage.Clear` y `BlendPixel` no son accesibles a través del contrato.

Cada familia:

- es pura respecto de la fuente inmutable;
- tiene orden y semillas deterministas;
- consume un máximo fijo de iteraciones;
- devuelve expresión cuantizada o razones de descarte;
- no captura excepciones para convertir fallos de programación en “no aplicable”.

### 5.6 Evaluación y rasterización

```csharp
public sealed class FunctionalRasterizer
{
    public SicImage RasterizeMask(
        uint canvasWidth, uint canvasHeight,
        CompiledFunctionalExpression expression,
        FunctionalApplication application,
        FunctionalCoveragePolicy coverage,
        FunctionalRenderWorkCounter counter);
}
```

`FunctionalEvaluator`, implementado en F#, es iterativo, nunca recursivo. Preasigna un buffer acotado por nodos, rechaza no finitos y cobra trabajo antes de cada operación. El rasterizador C# solo recibe un `CompiledFunctionalExpression` producido por el núcleo semántico y la misma `FunctionalApplication` almacenada en el candidato; no se le pasa color o grosor por una vía lateral. El rasterizador solo visita la intersección `bounds ∩ canvas`, evalúa centros de píxel en la primera tanda y usa `SicImage.BlendPixel` para mantener `source-over`.

### 5.7 Orquestación

`FunctionalSynthesisEngine.Synthesize(SicImage, FunctionalSynthesisProfile, CancellationToken)` ejecutará en orden:

1. extraer regiones;
2. enumerar familias habilitadas en orden estable;
3. ajustar con presupuesto;
4. cuantizar;
5. mapear al núcleo F#, validar, canonicalizar, compilar, calcular presupuesto estático y deduplicar;
6. rechazar cualquier DAG/estilo fuera de contrato o presupuesto;
7. rasterizar la representación ya validada y medir calidad/trabajo dinámico;
8. verificar que el trabajo dinámico no excede la cota y rechazar por calidad;
9. construir el frente de Pareto;
10. devolver candidatos y reporte, sin emitir `SicProgram`.

No implementará un `ISicCandidateSource` hasta existir un backend capaz de materializar una propuesta completa verificable.

## 6. Flujo de datos y fronteras de confianza

```text
SicImage RGBA8 (entrada pública; se copia inmediatamente a snapshot inmutable)
        |
        v
RegionExtractor --> regiones/máscaras validadas
        |
        v
Family.Fit --> expresión cruda + conteos de búsqueda
        |
        v
Quantizer --> expresión cuantizada
        |
        v
F# mapper/compiler --> handle opaco, canónico, tipado, finito y presupuestado
        |
        v
Reference Rasterizer --> SicImage candidato + trabajo dinámico
        |
        v
Quality + Cost --> rechazo o frente de Pareto
        |
        +--> reporte/benchmark
        |
        `--> futuro backend serial (solo tanda 5)
```

Fronteras obligatorias:

- ningún DAG se evalúa antes de validarse;
- se mide la expresión cuantizada, no la solución continua ideal;
- los bytes son estimados en las tandas 1–4 y se etiquetan como tales;
- solo un artefacto realmente serializado puede aportar `SerializedBytes`;
- un candidato funcional jamás entra en `SicSmallestExactCandidatePolicy` como si ya fuera Exact Core.

## 7. Estrategia de error y determinismo

- Entrada inválida de API pública: `ArgumentException` o derivada.
- Límite de búsqueda alcanzado: resultado normal con razón estructurada, no excepción.
- Cancelación externa: `OperationCanceledException` propagada.
- DAG inválido, no finito o presupuesto excedido: candidato rechazado antes de rasterizar, o excepción funcional tipada si se viola dentro del evaluator.
- Bug/invariante imposible: excepción; no usar `try/catch` general para ocultarlo.
- Colecciones y familias se recorren en orden explícito; no depender del orden de `Dictionary` como contrato.
- Tras aplicar restricciones duras y dominancia de Pareto, el desempate usa un orden total: `MaximumChannelError`, `DifferentPixels`, `MeanAbsoluteChannelError`, `CoverageError`, `BoundaryError`, `DifferentPixelRatio`, bytes estimados, `CompileWork.TotalUnits`, `RenderWork.StaticUnits`, nodos, profundidad, nombre ordinal y hash canónico. Cada `double` debe ser finito y normalizado (`-0` a `+0`) antes de comparar; el perfil Exact exige cero en todos los componentes.
- Tests repetidos comparan expresión canónica, métricas deterministas y RGBA8 byte a byte. Los tiempos de pared quedan excluidos de esa comparación.

## 8. Tandas de implementación

Cada tanda es un lote integrable. Las tareas marcadas como gate son condiciones de salida, no trabajo opcional.

### Tanda 1 — Núcleo funcional y vertical slice

**Objetivo:** demostrar evaluación, cuantización y rasterización deterministas sin tocar Exact Core.

**Cambios físicos**

- Crear `SIC.Functional.Contracts`, `SIC.Functional.Core.FSharp`, `SIC.Functional.Rendering`, un `SIC.Functional.Synthesis` mínimo y sus proyectos de tests.
- Implementar el contrato C# mínimo y su DU F# interna, mapper total para contratos válidos, validación topológica, perfiles conservadores, work counter y evaluator F# iterativo.
- Implementar `CircleSdf`, suma, resta, multiplicación, mínimo, máximo y absoluto; reservar sin habilitar los opcodes posteriores solo si su semántica ya está probada.
- Implementar raster de máscara con cobertura binaria en centros de píxel.
- Implementar `FunctionalQuantizer` en el proyecto mínimo `SIC.Functional.Synthesis` y `FunctionalCanonicalizer` en `SIC.Functional.Core.FSharp`; la tanda 2 amplía esos mismos proyectos sin mover tipos entre ensamblados.
- Añadir vectores sintéticos de círculo, línea implícita y casos frontera.

**Pruebas mínimas**

- unidad por opcode, aridad, tipo, índices, profundidad y no finitos;
- round-trip C# → DU F# → forma canónica pública para todos los opcodes habilitados, probado mediante servicios públicos sin exponer la DU;
- contratos opcode/payload incompatibles no ingresan en la DU y producen errores estructurados deterministas;
- property tests deterministas generados internamente, sin dependencia obligatoria de paquete;
- la cota estática nunca subestima el contador dinámico;
- bounds fuera/parcialmente dentro del canvas;
- misma expresión produce el mismo RGBA8 y hash en ejecuciones repetidas;
- suite completa existente sin cambios de resultados.

**Gate 1**

- 100 % de vectores repetibles;
- cero `NaN`, infinito, ciclos o referencias futuras aceptados;
- los golden mínimos de círculo centrado con radio entero, semiplano de línea implícita y bounds recortados reproducen exactamente su máscara RGBA8 esperada (`DifferentPixels == 0` y error cero); informar un error sin alcanzar estos oráculos no supera el gate;
- ningún proyecto estable referencia los proyectos funcionales.
- ninguna API pública funcional expone tipos de representación de `FSharp.Core` ni permite construir un handle compilado sin validación.

**No incluido:** extracción de imágenes reales, composición, CLI, formato.

### Tanda 2 — Fitting acotado, regiones y modelo de coste

**Objetivo:** producir candidatos medibles desde un raster y compararlos limpiamente.

**Cambios físicos**

- Ampliar `SIC.Functional.Synthesis` y sus tests creados en la tanda 1.
- Implementar regiones rectangulares/máscaras y extracción de contorno con orden determinista.
- Implementar `IFunctionalFamily` para campo de línea implícita, campo cuadrático implícito y círculo SDF. Las tres producen escalares y se miden con `RasterizeMask`; las curvas paramétricas `Vec2` quedan fuera hasta que la tanda 4 cierre su muestreo.
- Implementar optimizer acotado, degeneraciones y cuantización dentro del loop.
- Centralizar comparación RGBA/coverage/borde en una utilidad funcional compartida; no duplicar otra vez la lógica por runner.
- Implementar restricciones duras, frente de Pareto y desempate estable.
- Emitir reporte por región con explorados, podados, iteraciones, bytes estimados, error, trabajo y razones de descarte.

**Pruebas mínimas**

- datasets exactos, ruidosos, degenerados y transparentes;
- semilla/orden constante y cancelación propagada;
- fotografía y ruido se rechazan antes de búsqueda profunda mediante límites, no mediante heurísticas opacas;
- cuantización nunca se omite en la medición final;
- casos positivos a 3 resoluciones como mínimo;
- control negativo donde la primitiva SIC existente es mejor.

**Gate 2**

- límites de regiones/candidatos/iteraciones comprobados;
- al menos tres familias positivas en tres resoluciones producen resultados estables;
- el estimador declara y prueba su `EstimateScope`; en esta tanda solo se compara `SingleRegionFullCanvas` contra un `SicProgram` convencional del mismo canvas, incluyendo en ambos fondo, aplicación y overhead de contenedor atribuible. Las estimaciones regionales no sustentan afirmaciones de ahorro;
- al menos un caso domina a su baseline equivalente en error y trabajo, y el posible ahorro de bytes queda etiquetado como preliminar; el umbral del 10 % se difiere al artefacto completo de la tanda 3;
- Exact Core conserva todos sus tests.

**Regla de parada:** si ninguna familia aporta una mejora repetible, archivar el experimento; no avanzar a composición para fabricar una victoria.

### Tanda 3 — Composición regional limitada y benchmark reproducible

**Objetivo:** probar valor adicional sin explosión combinatoria ni afirmaciones basadas en ejemplos aislados.

**Cambios físicos**

- Añadir SDF de rectángulo y segmento.
- Añadir unión, intersección y diferencia binarias mediante `min`, `max` y negación con canonicalización definida.
- Implementar compositor de candidatos regionales con orden alfa explícito y verificación global.
- Limitar composición a profundidad pequeña configurada; podar antes de evaluar duplicados mediante hash estructural.
- Crear `SIC.Functional.Benchmarking` con salida JSON/CSV/Markdown compatible conceptualmente con el harness existente.
- Versionar corpus A–J: línea, cuadrática, círculo, perforada, contorno cerrado, gradiente no soportado, textura, irregular, fotografía y DAG adversarial; usar varias resoluciones.
- Comparar siempre, a scope `ComposedFullCanvas`, contra mejor SIC Exact Core, PNG y WebP lossless suministrado. La estimación funcional incluye cabecera/contenedor, recursos de todas las regiones, aplicación y orden de composición; no se mezcla con costes `RegionalPayload`. Para `BoundedLossy`, etiquetar que esos baselines no están en el mismo régimen de calidad.

**Pruebas mínimas**

- canonicalización idempotente, hash estable y equivalencias conmutativas definidas;
- source-over y orden regional verificados globalmente;
- crecimiento de candidatos acotado en entradas adversariales;
- reporte conserva métricas crudas y motivos de rechazo;
- benchmark reproducible con hashes y configuración completa.

**Gate 3**

- no se excede ningún presupuesto aun con casos adversariales;
- composición aporta valor medible sobre familias simples en más de un caso/resolución;
- al menos un artefacto funcional completo estimado ahorra 10 % frente al mejor SIC convencional de canvas completo, o mejora error con bytes y trabajos no mayores; la conclusión sigue marcada como estimación hasta existir serialización real;
- fotografía, ruido y formas ya óptimas se rechazan honestamente;
- el informe permite reconstruir perfil, corpus, seeds, hashes y baselines.

**Regla de parada:** si el número de candidatos toca sistemáticamente el límite o la composición no mejora el frente, conservar solo las familias simples.

### Tanda 4 — Semántica robusta y backend experimental

**Objetivo:** cerrar una semántica candidata a interoperabilidad antes de diseñar bytes.

**Cambios físicos**

- Introducir, solo entonces, evaluación `Vec2` y `RasterizeCurve`; fijar muestreo/subdivisión de curvas y un único patrón de antialiasing de submuestras enteras/racionales, documentando bordes inclusivos, grosor, fill rule, cobertura y conversión a RGBA8.
- Formalizar redondeo `float32`, cero con signo, subnormales, comparación SDF, saturación y no finitos.
- Añadir clipping, transformaciones permitidas y composición compatibles con el renderer SIC, sin modificarlo.
- Completar `FunctionalProgramValidator` y `FunctionalExpressionCompiler` en el núcleo F#, además del contador dinámico de defensa; no duplicar reglas semánticas en el rasterizador C#.
- Incorporar fuzzing de DAG, máscaras, bounds, parámetros extremos y presupuestos.
- Optimizar solo después de golden tests; cualquier ruta optimizada se compara diferencialmente con el evaluator escalar.
- Medir evaluator y rasterizador por separado en .NET: MPix/s, asignaciones, static/dynamic work units.

**Pruebas mínimas**

- golden RGBA8 para todas las primitivas, booleanas, bounds, transformaciones y AA;
- resultados idénticos entre Debug/Release y ejecuciones repetidas en entornos CI disponibles;
- ningún input aceptado causa recursión, OOM previsible o trabajo superior al validado;
- differential tests de cualquier optimización;
- regresión completa de Exact Core.

**Gate 4**

- no quedan decisiones numéricas o de rasterización abiertas para el subconjunto propuesto;
- estimación estática conservadora en 100 % de tests/fuzz corpus;
- throughput y memoria cumplen umbrales fijados antes de medir;
- seguridad y vectores dorados reciben revisión explícita.

### Tanda 5 — Decisión de perfil serial e integración opt-in

**Objetivo:** solo si Gates 1–4 pasan, convertir el experimento probado en un perfil derivado; si no, cerrar con informe de no adopción.

**Paso 5A: ADR obligatorio antes de código**

Crear un documento de decisión que cierre:

- identidad/negociación del perfil y versión; no reutilizar silenciosamente `0.1`;
- ubicación, versión y cardinalidad del recurso `FUNC`;
- layout exacto de nodos, parámetros, índices, endianness, alineación y orden canónico;
- flags, opcodes e interacción con `PLTE`, `SYMB`, `PATT`, `CODE` y CRC;
- referencias cruzadas, rechazo de ciclos y chunks críticos desconocidos;
- límites normativos frente a límites operativos;
- instrucciones de aplicación y semántica de bounds/color/AA;
- compatibilidad y rechazo explícito por consumidores Exact Core.

**Paso 5B: proyectos, solo tras aprobar el ADR**

```text
src/SIC.Functional.Format/
src/SIC.Functional.Validation/
src/SIC.Functional.Runtime/
tests/SIC.Functional.Format.Tests/
tests/SIC.Functional.Validation.Tests/
tests/SIC.Functional.Runtime.Tests/
```

El perfil derivado mantiene parser, serializer, validator y runtime separados de Exact Core. No se agregará `FUNC` directamente a `SicBinaryLoader` ni a `SicRenderer` estable como atajo.

**Paso 5C: adaptador opt-in**

- Crear un backend que materialice un artefacto funcional completo.
- Integrarlo mediante configuración explícita de compilador experimental, no en el constructor por defecto de `SicRasterCompiler`.
- Reutilizar la disciplina de evaluación: serializar, recargar, validar, renderizar y medir el artefacto cuantizado.
- Añadir CLI experimental inequívoca o flag explícito; `sic compile` estable mantiene Exact Core por defecto.
- El selector usa señales funcionales solo para preselección; la elección final usa bytes reales y calidad compatible.

**Pruebas mínimas**

- golden bytes y round-trip canónico;
- archivos válidos, truncados, duplicados, con índices inválidos, ciclos, no finitos, overflow y chunks desconocidos;
- Exact Core rechaza de forma limpia el perfil funcional;
- el perfil funcional no acepta un archivo Exact/Functional ambiguo;
- presupuesto estático antes de asignar/renderizar y contador dinámico durante ejecución;
- integración CLI opt-in y benchmark de artefactos reales.

**Gate 5 / decisión final**

Publicar una decisión `integrar`, `reducir`, `mantener experimental` o `abandonar`, sustentada por el corpus completo. Solo `integrar` autoriza proponer cambios normativos posteriores; este plan no los declara automáticamente parte de SIC Exact Core v0.1.

## 9. Matriz de propiedad por capa

| Responsabilidad | Dueño | No debe hacer |
|---|---|---|
| Contratos C# interoperables, perfiles y resultados | `SIC.Functional.Contracts` | contener DU, evaluar, ajustar o serializar |
| DU interna, mapeo, reglas, canonicalización, validación y evaluación del DAG | `SIC.Functional.Core.FSharp` | exponer la DU o depender de synthesis/rendering |
| Rasterizar el handle semántico validado | `SIC.Functional.Rendering` | reinterpretar el contrato crudo, descubrir estructura o elegir candidato |
| Regiones, fitting, composición, coste | `SIC.Functional.Synthesis` | interpretar bytes o modificar renderer estable |
| Medición y reporte | `SIC.Functional.Benchmarking` | alterar decisiones para mejorar resultados |
| Bytes funcionales futuros | `SIC.Functional.Format` | validar semántica completa o renderizar |
| Seguridad semántica futura | `SIC.Functional.Validation` | reparar archivos inválidos |
| Ejecución de perfil futuro | `SIC.Functional.Runtime` | sintetizar o descubrir regiones |
| Exact Core estable | proyectos `SIC.*` actuales | depender del experimento antes de adopción |

## 10. Estrategia de pruebas transversal

### Unitarias

- aridad, tipos, topología, profundidad, canonicalización y hashing;
- mapeo completo entre contrato C# e IR F#, encapsulamiento de la DU y errores estructurados de frontera;
- cada opcode en valores normales y frontera;
- cuantización y fitting de casos exactos/degenerados;
- métricas con alfa/transparencia;
- Pareto, desempate y límites con overflow.

### Propiedades y fuzzing

- todo DAG aceptado termina dentro del presupuesto;
- canonicalizar dos veces equivale a una vez;
- la evaluación aceptada nunca produce no finitos;
- trabajo estático `>=` trabajo dinámico;
- bounds impiden evaluación fuera de la región;
- serializar/cargar conserva IR canónica cuando exista formato;
- ningún input arbitrario causa stack overflow.

### Integración y golden

- candidato cuantizado contra fuente;
- mezcla regional y `source-over`;
- salida y reporte idénticos entre repeticiones;
- rechazo estable de controles negativos;
- todos los vectores Exact Core siguen pasando;
- rechazo cruzado de perfiles en la tanda 5.

### Benchmark

Cada resultado debe registrar:

- commit, runtime, sistema, arquitectura y configuración;
- caso, resolución, seed y hashes de entradas/salidas;
- perfil exacto o lossy y todos sus límites;
- bytes estimados o reales claramente distinguidos;
- vector de error completo;
- trabajo de compilación/render determinista;
- tiempo, asignaciones y MPix/s;
- candidatos explorados/podados y razones de descarte;
- mejor SIC convencional, PNG y WebP disponible.

## 11. Criterios globales de aceptación

La iniciativa se considera implementada exitosamente solo si:

1. mantiene 100 % de la suite Exact Core;
2. produce expresiones, reportes y raster RGBA8 deterministas;
3. rechaza ciclos, referencias futuras, no finitos y desbordes antes de ejecución;
4. nunca subestima trabajo ejecutado;
5. demuestra mejora repetible en al menos tres familias y tres resoluciones;
6. identifica y rechaza fotografía, ruido y casos donde una primitiva existente es superior;
7. compara artefactos cuantizados y, al final, bytes realmente serializados;
8. no presenta resultados `BoundedLossy` como equivalentes a baselines lossless;
9. preserva separación entre compilación, validación, ejecución y render;
10. mantiene el perfil desactivado por defecto hasta una decisión normativa explícita.

Fracasar un gate no es un fallo de ingeniería: es una conclusión válida del experimento. Se documentará la evidencia y se detendrá la inversión en la rama que no aporte valor.

## 12. Definición de terminado por tanda

Una tanda está terminada cuando:

- todos sus proyectos compilan con warnings tratados conforme a la configuración vigente;
- sus tests unitarios, integración y regresión pasan;
- el código público tiene XML docs donde el resto del repositorio las exige;
- no hay archivos, tipos u opcodes especulativos sin consumidor probado;
- límites y errores son observables en reportes;
- el benchmark/golden correspondiente queda versionado;
- el gate está evaluado por escrito con evidencia y decisión;
- la siguiente tanda puede comenzar sin refactor destructivo de los contratos cerrados.

## 13. Orden operativo resumido

| Tanda | Entrega | Cambia formato estable | Condición para avanzar |
|---:|---|:---:|---|
| 1 | IR + evaluator + raster de referencia | No | determinismo y seguridad básica |
| 2 | regiones + fitting + coste/Pareto | No | valor repetible de familias simples |
| 3 | composición limitada + benchmark | No | valor sin explosión combinatoria |
| 4 | semántica cerrada + robustez | No | golden, presupuesto y rendimiento |
| 5 | ADR + perfil separado + opt-in | No por defecto | decisión explícita basada en datos |

Este orden protege el contrato congelado, adelanta las pruebas que pueden invalidar la hipótesis y difiere el trabajo irreversible de formato hasta disponer de semántica, seguridad y beneficio empírico demostrados.

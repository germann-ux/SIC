param(
    [string]$OutputRoot,
    [string]$Resolutions = "16,32,64",
    [string]$Profile = "exact",
    [int]$Seed = 1729,
    [switch]$RequireWebp
)

$ErrorActionPreference = "Stop"

function Invoke-LoggedStep([string]$Name, [string]$LogPath, [scriptblock]$Command) {
    Write-Host "==> $Name"
    $started = Get-Date
    $output = & $Command 2>&1
    $exitCode = if ($LASTEXITCODE -is [int]) { $LASTEXITCODE } else { 0 }
    $duration = (Get-Date) - $started

    $directory = Split-Path -Parent $LogPath
    if (-not [string]::IsNullOrWhiteSpace($directory)) {
        New-Item -ItemType Directory -Force -Path $directory | Out-Null
    }

    $log = @(
        "step=$Name"
        "started=$($started.ToUniversalTime().ToString("O"))"
        "durationMs=$([int64]$duration.TotalMilliseconds)"
        "exitCode=$exitCode"
        ""
        $output
    )
    Set-Content -Path $LogPath -Value $log -Encoding UTF8

    if ($exitCode -ne 0) {
        throw "$Name failed with exit code $exitCode. See $LogPath"
    }
}

$repo = Resolve-Path (Join-Path $PSScriptRoot "..")
Push-Location $repo
try {
    $commit = (& git rev-parse --short HEAD 2>$null)
    if ([string]::IsNullOrWhiteSpace($commit)) {
        $commit = "unknown"
    }

    if ([string]::IsNullOrWhiteSpace($OutputRoot)) {
        $stamp = [DateTimeOffset]::UtcNow.ToString("yyyyMMddTHHmmssZ")
        $OutputRoot = Join-Path $repo "benchmarks/results/${stamp}_${commit}_functional_readiness"
    }

    $OutputRoot = [System.IO.Path]::GetFullPath($OutputRoot)
    if ((Test-Path -LiteralPath $OutputRoot) -and
        @(Get-ChildItem -Force -LiteralPath $OutputRoot).Count -gt 0) {
        throw "OutputRoot must be new or empty to avoid mixing evidence from separate runs: $OutputRoot"
    }
    New-Item -ItemType Directory -Force -Path $OutputRoot | Out-Null
    New-Item -ItemType Directory -Force -Path (Join-Path $OutputRoot "logs") | Out-Null
    New-Item -ItemType Directory -Force -Path (Join-Path $OutputRoot "test-results/debug") | Out-Null
    New-Item -ItemType Directory -Force -Path (Join-Path $OutputRoot "test-results/release") | Out-Null

    & (Join-Path $PSScriptRoot "check-environment.ps1") -OutputPath (Join-Path $OutputRoot "environment.json")

    Invoke-LoggedStep "dotnet restore locked" (Join-Path $OutputRoot "logs/restore.log") {
        dotnet restore SIC.sln --locked-mode
    }

    Invoke-LoggedStep "dotnet build Debug" (Join-Path $OutputRoot "logs/build-debug.log") {
        dotnet build SIC.sln -c Debug --no-restore
    }

    Invoke-LoggedStep "dotnet build Release" (Join-Path $OutputRoot "logs/build-release.log") {
        dotnet build SIC.sln -c Release --no-restore
    }

    Invoke-LoggedStep "dotnet test Debug" (Join-Path $OutputRoot "logs/test-debug.log") {
        dotnet test SIC.sln -c Debug --no-build --logger "trx;LogFilePrefix=debug" --results-directory (Join-Path $OutputRoot "test-results/debug")
    }

    Invoke-LoggedStep "dotnet test Release" (Join-Path $OutputRoot "logs/test-release.log") {
        dotnet test SIC.sln -c Release --no-build --logger "trx;LogFilePrefix=release" --results-directory (Join-Path $OutputRoot "test-results/release")
    }

    Invoke-LoggedStep "dotnet test discovery" (Join-Path $OutputRoot "logs/test-discovery.log") {
        dotnet test SIC.sln -c Release --no-build --list-tests
    }

    Invoke-LoggedStep "functional native benchmark" (Join-Path $OutputRoot "logs/functional-benchmark.log") {
        dotnet run --project benchmarks/SIC.Functional.BenchmarkRunner/SIC.Functional.BenchmarkRunner.csproj -c Release --no-build -- `
            --corpus benchmarks/corpus/functional-a-j.manifest.json `
            --resolutions $Resolutions `
            --profile $Profile `
            --seed $Seed `
            --require-webp $($RequireWebp.IsPresent.ToString().ToLowerInvariant()) `
            --output $OutputRoot
    }

    Invoke-LoggedStep "functional blind proxy benchmark" (Join-Path $OutputRoot "logs/functional-blind-benchmark.log") {
        dotnet run --project benchmarks/SIC.Functional.BenchmarkRunner/SIC.Functional.BenchmarkRunner.csproj -c Release --no-build -- `
            --corpus benchmarks/corpus/functional-blind-proxies.manifest.json `
            --resolutions $Resolutions `
            --profile $Profile `
            --seed 7919 `
            --require-webp $($RequireWebp.IsPresent.ToString().ToLowerInvariant()) `
            --output (Join-Path $OutputRoot "blind-proxies")
    }

    $benchmarkReport = Get-Content -Raw -LiteralPath (Join-Path $OutputRoot "results.json") | ConvertFrom-Json
    $blindBenchmarkReport = Get-Content -Raw -LiteralPath (Join-Path $OutputRoot "blind-proxies/results.json") | ConvertFrom-Json
    $functionalArtifactCount = @($benchmarkReport.results | Where-Object { $null -ne $_.functionalRgba }).Count
    $potentialValueCount = @($benchmarkReport.results | Where-Object { $_.functional.decision -eq "PotentialValueEstimateOnly" }).Count
    $laboratoryDecision = if ($potentialValueCount -gt 0) { "review-potential-value" } else { "maintain-experimental" }

    function Get-TestSummary([string]$Configuration, [string]$Path) {
        $summary = [ordered]@{ configuration = $Configuration; total = 0; executed = 0; passed = 0; failed = 0; skipped = 0; files = 0 }
        foreach ($trx in Get-ChildItem -Path $Path -Filter "*.trx" -File) {
            [xml]$document = Get-Content -Raw -LiteralPath $trx.FullName
            $counters = $document.TestRun.ResultSummary.Counters
            $summary.total += [int]$counters.total
            $summary.executed += [int]$counters.executed
            $summary.passed += [int]$counters.passed
            $summary.failed += [int]$counters.failed
            $summary.skipped += [int]$counters.notExecuted
            $summary.files++
        }
        return $summary
    }

    $testSummary = [ordered]@{
        schema = "sic-functional-test-summary-v1"
        debug = (Get-TestSummary "Debug" (Join-Path $OutputRoot "test-results/debug"))
        release = (Get-TestSummary "Release" (Join-Path $OutputRoot "test-results/release"))
    }
    $testSummary | ConvertTo-Json -Depth 4 | Set-Content -Path (Join-Path $OutputRoot "test-summary.json") -Encoding UTF8

    $conformance = @"
# SIC Functional Laboratory Conformance

- Commit: ``$(& git rev-parse HEAD)``
- Profile: ``$Profile``
- WebP required for this run: ``$($RequireWebp.IsPresent)``
- Functional RGBA artifacts produced: ``$functionalArtifactCount``
- Estimate-only potential-value cases: ``$potentialValueCount``
- Laboratory decision: ``$laboratoryDecision``
- Blind proxy cases executed: ``$($blindBenchmarkReport.results.Count)``

| Requirement | Evidence | Status |
|---|---|---|
| Closed typed grammar and validation before execution | ``logs/test-release.log``; ``test-results/release/`` | implemented |
| Compile and render work budgets | ``results.json``; functional core/rendering tests | implemented |
| Quantized candidate verification | ``results.json``; synthesis tests | implemented |
| Deterministic RGBA and canonical hashes | ``results.json``; ``artifacts/rgba-functional/`` | implemented |
| Comparable SIC/PNG/WebP baselines | ``results.json``; ``artifacts/`` | WebP may be unavailable in smoke |
| Explicit rejection and no arbitrary execution | ``results.json``; ``report.md`` | implemented |
| Functional color fields | n/a | not implemented; blocked by laboratory gate |
| Real functional serialization/runtime | n/a | not implemented; blocked by ADR-0001 |
| Stable selector/CLI integration | n/a | not implemented; blocked by ADR-0001 |
| Held-out negative proxies | ``blind-proxies/results.json`` | implemented |
| Licensed real image corpus | ``corpus-manifest.json`` and blind proxies are synthetic | not implemented; required before serial gate |
"@
    Set-Content -Path (Join-Path $OutputRoot "functional_conformance.md") -Value $conformance -Encoding UTF8

    $summary = [ordered]@{
        schema = "sic-functional-readiness-v1"
        generatedUtc = [DateTimeOffset]::UtcNow.ToString("O")
        commit = (& git rev-parse HEAD)
        profile = $Profile
        seed = $Seed
        requireWebp = $RequireWebp.IsPresent
        functionalArtifactCount = $functionalArtifactCount
        potentialValueCount = $potentialValueCount
        blindProxyCaseCount = $blindBenchmarkReport.results.Count
        laboratoryDecision = $laboratoryDecision
        resolutions = $Resolutions
        outputRoot = $OutputRoot
        status = "complete"
        requiredNextReview = @(
            "Review functional-benchmark/report.md for accepted candidates and baseline comparisons."
            "Keep SIC Functional experimental until bytes are real and gate evidence is reviewed."
        )
    }
    $summary | ConvertTo-Json -Depth 4 | Set-Content -Path (Join-Path $OutputRoot "summary.json") -Encoding UTF8
    Write-Host "Readiness evidence written to $OutputRoot"
}
finally {
    Pop-Location
}

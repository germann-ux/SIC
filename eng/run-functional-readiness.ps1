param(
    [string]$OutputRoot,
    [string]$Resolutions = "16,32,64",
    [string]$Profile = "exact",
    [int]$Seed = 1729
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
        dotnet test SIC.sln -c Debug --no-build --logger "trx;LogFileName=debug.trx" --results-directory (Join-Path $OutputRoot "test-results/debug")
    }

    Invoke-LoggedStep "dotnet test Release" (Join-Path $OutputRoot "logs/test-release.log") {
        dotnet test SIC.sln -c Release --no-build --logger "trx;LogFileName=release.trx" --results-directory (Join-Path $OutputRoot "test-results/release")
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
            --output (Join-Path $OutputRoot "functional-benchmark")
    }

    $summary = [ordered]@{
        schema = "sic-functional-readiness-v1"
        generatedUtc = [DateTimeOffset]::UtcNow.ToString("O")
        commit = (& git rev-parse HEAD)
        profile = $Profile
        seed = $Seed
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

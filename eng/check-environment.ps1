param(
    [string]$OutputPath
)

$ErrorActionPreference = "Stop"

function Get-CommandInfo([string]$Name) {
    $command = Get-Command $Name -ErrorAction SilentlyContinue
    if ($null -eq $command) {
        $resolved = Find-ExecutableOnKnownPath $Name
        if ($null -ne $resolved) {
            $command = [pscustomobject]@{ Source = $resolved }
        }
    }
    if ($null -eq $command) {
        return [ordered]@{
            available = $false
            path = $null
            version = $null
        }
    }

    $version = $null
    try {
        $version = (& $command.Source -version 2>&1 | Select-Object -First 1) -join ""
    } catch {
        try {
            $version = (& $command.Source --version 2>&1 | Select-Object -First 1) -join ""
        } catch {
            $version = $null
        }
    }

    [ordered]@{
        available = $true
        path = $command.Source
        version = $version
    }
}

function Find-ExecutableOnKnownPath([string]$Name) {
    $paths = @(
        [Environment]::GetEnvironmentVariable("PATH", "Process"),
        [Environment]::GetEnvironmentVariable("PATH", "User"),
        [Environment]::GetEnvironmentVariable("PATH", "Machine")
    )
    $extensions = if ($IsWindows -or $env:OS -eq "Windows_NT") { @("", ".exe") } else { @("") }
    $seen = New-Object 'System.Collections.Generic.HashSet[string]' ([StringComparer]::OrdinalIgnoreCase)
    foreach ($pathValue in $paths) {
        if ([string]::IsNullOrWhiteSpace($pathValue)) {
            continue
        }
        foreach ($directory in $pathValue.Split([IO.Path]::PathSeparator, [StringSplitOptions]::RemoveEmptyEntries)) {
            $trimmed = $directory.Trim()
            if ([string]::IsNullOrWhiteSpace($trimmed) -or -not $seen.Add($trimmed)) {
                continue
            }
            foreach ($extension in $extensions) {
                $candidate = Join-Path $trimmed ($Name + $extension)
                if (Test-Path -LiteralPath $candidate -PathType Leaf) {
                    return $candidate
                }
            }
        }
    }
    return $null
}

function Invoke-Capture([scriptblock]$Command) {
    try {
        return (& $Command 2>&1) -join "`n"
    } catch {
        return $_.Exception.Message
    }
}

$python = Get-Command python3 -ErrorAction SilentlyContinue
if ($null -eq $python) {
    $python = Get-Command python -ErrorAction SilentlyContinue
}

$environment = [ordered]@{
    generatedUtc = [DateTimeOffset]::UtcNow.ToString("O")
    dotnetInfo = Invoke-Capture { dotnet --info }
    dotnetSdks = Invoke-Capture { dotnet --list-sdks }
    pythonVersion = if ($null -eq $python) { $null } else { Invoke-Capture { & $python.Source --version } }
    gitCommit = Invoke-Capture { git rev-parse HEAD }
    gitStatus = Invoke-Capture { git status --short }
    os = [ordered]@{
        platform = [System.Runtime.InteropServices.RuntimeInformation]::OSDescription
        architecture = [System.Runtime.InteropServices.RuntimeInformation]::OSArchitecture.ToString()
        processArchitecture = [System.Runtime.InteropServices.RuntimeInformation]::ProcessArchitecture.ToString()
        uname = if (Get-Command uname -ErrorAction SilentlyContinue) { Invoke-Capture { uname -a } } else { $null }
    }
    nativeDependencies = [ordered]@{
        cwebp = Get-CommandInfo "cwebp"
        dwebp = Get-CommandInfo "dwebp"
    }
}

$json = $environment | ConvertTo-Json -Depth 8
if ([string]::IsNullOrWhiteSpace($OutputPath)) {
    $json
} else {
    $directory = Split-Path -Parent $OutputPath
    if (-not [string]::IsNullOrWhiteSpace($directory)) {
        New-Item -ItemType Directory -Force -Path $directory | Out-Null
    }
    Set-Content -Path $OutputPath -Value $json -Encoding UTF8
}

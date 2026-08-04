param(
    [string]$OutputPath
)

$ErrorActionPreference = "Stop"

function Get-CommandInfo([string]$Name) {
    $command = Get-Command $Name -ErrorAction SilentlyContinue
    if ($null -eq $command) {
        return [ordered]@{
            available = $false
            path = $null
            version = $null
        }
    }

    $version = $null
    try {
        $version = (& $Name -version 2>&1 | Select-Object -First 1) -join ""
    } catch {
        try {
            $version = (& $Name --version 2>&1 | Select-Object -First 1) -join ""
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

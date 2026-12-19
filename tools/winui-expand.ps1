<#
.SYNOPSIS
    PowerShell wrapper for the winui-expand CLI.

.DESCRIPTION
    Runs the CLI from a prebuilt DLL when one is present (Release first, then
    Debug), otherwise falls back to 'dotnet run' against the project in
    tools\winui-expand. Set WINUI_EXPAND_CLI_DLL to point at a specific DLL.

.EXAMPLE
    .\tools\winui-expand.ps1 check
    .\tools\winui-expand.ps1 check --build 22621
    .\tools\winui-expand.ps1 init .\samples\WpfSample --dry-run
    .\tools\winui-expand.ps1 doctor .\samples\WpfSample
#>
[CmdletBinding()]
param(
    [Parameter(ValueFromRemainingArguments = $true)]
    [string[]]$Arguments
)

$ErrorActionPreference = 'Stop'

$scriptRoot = Split-Path -Parent $MyInvocation.MyCommand.Path
$projectDir = Join-Path $scriptRoot 'winui-expand'
$projectFile = Join-Path $projectDir 'winui-expand.csproj'

$dotnet = Get-Command dotnet -ErrorAction SilentlyContinue
if (-not $dotnet) {
    Write-Error "The .NET SDK host 'dotnet' was not found on PATH. Install the .NET 8 SDK: https://dotnet.microsoft.com/download"
    exit 1
}

$dllCandidates = @()
if ($env:WINUI_EXPAND_CLI_DLL) {
    $dllCandidates += $env:WINUI_EXPAND_CLI_DLL
}
$dllCandidates += Join-Path $projectDir 'bin\Release\net8.0\winui-expand.dll'
$dllCandidates += Join-Path $projectDir 'bin\Debug\net8.0\winui-expand.dll'

$dll = $dllCandidates | Where-Object { Test-Path $_ } | Select-Object -First 1

if ($dll) {
    if ($Arguments) {
        & dotnet $dll @Arguments
    } else {
        & dotnet $dll
    }
} elseif (Test-Path $projectFile) {
    if ($Arguments) {
        & dotnet run --project $projectFile -- @Arguments
    } else {
        & dotnet run --project $projectFile
    }
} else {
    Write-Error "Could not find the winui-expand CLI (no built DLL and no project at $projectFile)."
    exit 1
}

exit $LASTEXITCODE

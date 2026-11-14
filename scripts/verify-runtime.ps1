#requires -Version 5.1
<#
.SYNOPSIS
    Report the Windows integrity level of this process and a file, then probe a game directory for write access.

.DESCRIPTION
    Windows marks files created by a Low-integrity process with a Low mandatory label.
    A Low-integrity launcher cannot write a Medium-integrity game directory, which makes
    Forge, safe mode and modpack imports fail with AccessDenied.

    This script is intentionally read-only except for one temporary probe file. It returns:
        0  all requested checks passed
        1  integrity level was not Medium (or could not be determined)
        2  the write probe failed
        3  invalid arguments or missing path

.EXAMPLE
    powershell -ExecutionPolicy Bypass -File scripts\verify-runtime.ps1 `
        -FilePath artifacts\medium-run\NLMCL.exe `
        -GameDirectory E:\NLMCL-game\.minecraft `
        -RequireMedium
#>
[CmdletBinding()]
param(
    [string]$FilePath,
    [string]$GameDirectory,
    [switch]$RequireMedium,
    [switch]$AllowNonMedium
)

$ErrorActionPreference = 'Stop'

function Get-ShortIntegrityLevel {
    param([string]$Text)

    if ($Text -match 'Mandatory Label\\(Low|Medium|High|System)') {
        return $Matches[1]
    }
    if ($Text -match 'Mandatory Label\\([^:\r\n]+)') {
        return $Matches[1].Trim()
    }
    return 'Unknown'
}

function Get-ProcessIntegrityLevel {
    $text = (& whoami.exe /groups 2>&1 | Out-String)
    return Get-ShortIntegrityLevel $text
}

function Get-FileIntegrityLevel {
    param([string]$Path)

    $item = Get-Item -LiteralPath $Path -ErrorAction Stop
    $text = (& icacls.exe $item.FullName 2>&1 | Out-String)
    $level = Get-ShortIntegrityLevel $text
    # Windows omits the Mandatory Label line for the default Medium integrity.
    # An explicit Low/High label is printed; absence therefore means Medium.
    if ($level -eq 'Unknown') { return 'Medium' }
    return $level
}

function Test-GameDirectoryWrite {
    param([string]$Path)

    $created = $false
    $probe = $null
    $fullPath = $Path

    try {
        $fullPath = (Get-Item -LiteralPath $Path).FullName

        $probe = Join-Path $fullPath ('.nlmcl-write-probe-' + [Guid]::NewGuid().ToString('N') + '.tmp')
        $payload = [Text.Encoding]::UTF8.GetBytes('NLMCL runtime write probe')
        [IO.File]::WriteAllBytes($probe, $payload)
        $read = [IO.File]::ReadAllBytes($probe)
        if ($read.Length -ne $payload.Length) {
            throw 'probe read-back length mismatch'
        }
        return [pscustomobject]@{
            Path    = $fullPath
            Created = $created
            Success = $true
            Error   = $null
        }
    }
    catch {
        return [pscustomobject]@{
            Path    = $fullPath
            Created = $created
            Success = $false
            Error   = $_.Exception.Message
        }
    }
    finally {
        if ($probe -and (Test-Path -LiteralPath $probe)) {
            Remove-Item -LiteralPath $probe -Force -ErrorAction SilentlyContinue
        }
    }
}

$exitCode = 0
$processLevel = Get-ProcessIntegrityLevel
Write-Host ("Process integrity : {0}" -f $processLevel)

if ($processLevel -ne 'Medium' -and -not $AllowNonMedium) {
    $exitCode = 1
}

if ($FilePath) {
    if (-not (Test-Path -LiteralPath $FilePath)) {
        Write-Host "File not found: $FilePath" -ForegroundColor Red
        exit 3
    }

    $fileLevel = Get-FileIntegrityLevel $FilePath
    Write-Host ("File integrity    : {0}  ({1})" -f $fileLevel, (Get-Item -LiteralPath $FilePath).FullName)
    if ($fileLevel -ne 'Medium' -and -not $AllowNonMedium) {
        $exitCode = 1
    }
}

if ($GameDirectory) {
    if (-not (Test-Path -LiteralPath $GameDirectory -PathType Container)) {
        Write-Host "Game directory not found: $GameDirectory" -ForegroundColor Red
        exit 3
    }

    $probe = Test-GameDirectoryWrite $GameDirectory
    if ($probe.Success) {
        Write-Host ("Write probe       : OK  ({0})" -f $probe.Path) -ForegroundColor Green
    }
    else {
        Write-Host ("Write probe       : FAILED  ({0})" -f $probe.Path) -ForegroundColor Red
        Write-Host ("                    {0}" -f $probe.Error)
        if ($exitCode -eq 0) { $exitCode = 2 }
    }
}

if ($RequireMedium -and $exitCode -eq 0 -and -not $FilePath) {
    # A process-only check is useful, but the runbook requires a file check.
    Write-Host 'No -FilePath supplied; only the process integrity was checked.' -ForegroundColor Yellow
}

exit $exitCode

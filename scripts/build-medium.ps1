#requires -Version 5.1
<#
.SYNOPSIS
    Build NLMCL and create a Medium-integrity run folder under artifacts\medium-run.

.DESCRIPTION
    Build output copied with Copy-Item inherits the Low mandatory label of the source.
    Windows then blocks Forge/safe-mode/modpack writes into a Medium game directory.
    This script copies bytes with [IO.File]::ReadAllBytes/WriteAllBytes instead, which
    creates new files with the current (normally Medium) process token.

    It then verifies the exe label, probes the game directory for write access and
    launches one smoke process.

.EXAMPLE
    powershell -ExecutionPolicy Bypass -File scripts\build-medium.ps1
    powershell -ExecutionPolicy Bypass -File scripts\build-medium.ps1 -GameDirectory E:\NLMCL-game\.minecraft
#>
[CmdletBinding()]
param(
    [ValidateSet('Release')]
    [string]$Configuration = 'Release',
    [string]$Destination,
    [string]$GameDirectory,
    [int]$SmokeTimeoutSeconds = 20,
    [switch]$SkipSmoke
)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$artifactsRoot = Join-Path $root 'artifacts'
if (-not $Destination) { $Destination = Join-Path $artifactsRoot 'medium-run' }

$destinationFull = [IO.Path]::GetFullPath($Destination)
$artifactsFull = [IO.Path]::GetFullPath($artifactsRoot)
if (-not $destinationFull.StartsWith($artifactsFull, [StringComparison]::OrdinalIgnoreCase)) {
    throw "Destination must be under $artifactsFull (got $destinationFull)."
}

if (-not $GameDirectory) {
    $candidates = @(
        $env:NLMCL_GAME_DIR,
        'E:\NLMCL-game\.minecraft',
        (Join-Path $env:APPDATA '.minecraft')
    ) | Where-Object { $_ -and (Test-Path -LiteralPath $_ -PathType Container) }

    if ($candidates.Count -gt 0) { $GameDirectory = @($candidates)[0] }
}
if (-not $GameDirectory) {
    throw 'No game directory found. Pass -GameDirectory (for example E:\NLMCL-game\.minecraft).'
}
if (-not (Test-Path -LiteralPath $GameDirectory -PathType Container)) {
    throw "Game directory not found: $GameDirectory"
}

$dn = Join-Path $env:LOCALAPPDATA 'dsh-dotnet\dotnet.exe'
if (-not (Test-Path $dn)) {
    $dn = 'E:\NLMCL-tools\dotnet\dotnet.exe'
}
if (-not (Test-Path $dn)) { $dn = 'dotnet' }
if (-not (Get-Command $dn -ErrorAction SilentlyContinue) -and -not (Test-Path $dn)) {
    throw 'dotnet SDK not found. Install .NET SDK 8+ or set NLMCL_DOTNET.'
}

Write-Host "Building $Configuration ..." -ForegroundColor Cyan
& $dn build (Join-Path $root 'NLMCL.sln') -c $Configuration --nologo -v m
if ($LASTEXITCODE -ne 0) { throw "Build failed ($Configuration)." }

$source = Join-Path $root "src\NLMCL.App\bin\$Configuration\net48"
if (-not (Test-Path (Join-Path $source 'NLMCL.exe'))) {
    throw "Build output not found: $source"
}

function Get-IntegrityLevel {
    param([string]$Path)

    $text = (& icacls.exe $Path 2>&1 | Out-String)
    if ($text -match 'Mandatory Label\\(Low|Medium|High|System)') { return $Matches[1] }
    return 'Unknown'
}

function Remove-DirectoryEntry {
    param([string]$Path)

    if (-not (Test-Path -LiteralPath $Path)) { return }
    $item = Get-Item -LiteralPath $Path -Force
    if ($item.Attributes -band [IO.FileAttributes]::ReparsePoint) {
        # Remove the link only; never recurse into a junction target.
        & cmd.exe /c rmdir "`"$Path`"" | Out-Null
        if ($LASTEXITCODE -ne 0) { throw "Could not remove junction: $Path" }
        return
    }
    Get-ChildItem -LiteralPath $Path -Force | Remove-Item -Recurse -Force
}

Write-Host "Preparing Medium-integrity copy ..." -ForegroundColor Cyan
New-Item -ItemType Directory -Path (Split-Path -Parent $destinationFull) -Force | Out-Null

$previousStaging = $null
if (Test-Path -LiteralPath $destinationFull) {
    $existing = Get-Item -LiteralPath $destinationFull -Force
    if ($existing.Attributes -band [IO.FileAttributes]::ReparsePoint) {
        $previousStaging = @($existing.Target)[0]
    }
}
Remove-DirectoryEntry $destinationFull

# Remove the previous run's %TEMP% staging folder after the junction is gone.
$tempFull = [IO.Path]::GetFullPath($env:TEMP).TrimEnd('\') + '\'
if ($previousStaging -and
    [IO.Path]::GetFullPath($previousStaging).StartsWith($tempFull, [StringComparison]::OrdinalIgnoreCase) -and
    (Split-Path -Leaf $previousStaging) -match '^NLMCL-medium-run-[0-9a-f]+$') {
    Remove-Item -LiteralPath $previousStaging -Recurse -Force -ErrorAction SilentlyContinue
}

# The repository checkout itself can be Low-integrity (for example when created by an
# agent sandbox). New files then inherit Low from the parent directory and byte copying
# cannot fix that. In that case build in %TEMP% (normally Medium) and expose the run
# folder at artifacts\medium-run through a directory junction.
$artifactsLevel = Get-IntegrityLevel (Split-Path -Parent $destinationFull)
$copyTarget = $destinationFull
$useJunction = $false
if ($artifactsLevel -ne 'Medium') {
    $useJunction = $true
    $stagingRoot = Join-Path $env:TEMP ('NLMCL-medium-run-' + [Guid]::NewGuid().ToString('N'))
    $copyTarget = $stagingRoot
    Write-Host "  Parent is $artifactsLevel; staging at $stagingRoot and linking artifacts\medium-run." -ForegroundColor Yellow
}

New-Item -ItemType Directory -Path $copyTarget -Force | Out-Null

# Exclude runtime data and logs: this is a clean application copy, not a profile backup.
Get-ChildItem -LiteralPath $source -Recurse -File | ForEach-Object {
    $relative = $_.FullName.Substring($source.Length).TrimStart('\', '/')
    if ($relative -match '(^|\\)NLMCL-data($|\\)') { return }
    if ($_.Name -eq 'startup.log') { return }
    if ($_.Extension -ieq '.log') { return }

    $target = Join-Path $copyTarget $relative
    $parent = Split-Path -Parent $target
    [IO.Directory]::CreateDirectory($parent) | Out-Null
    [IO.File]::WriteAllBytes($target, [IO.File]::ReadAllBytes($_.FullName))
}

if ($useJunction) {
    $stagedExe = Join-Path $copyTarget 'NLMCL.exe'
    if (-not (Test-Path $stagedExe)) { throw "Copy failed: $stagedExe" }
    New-Item -ItemType Junction -Path $destinationFull -Target $copyTarget | Out-Null
}

$exe = Join-Path $destinationFull 'NLMCL.exe'
if (-not (Test-Path $exe)) { throw "Copy failed: $exe" }

Write-Host 'Checking integrity and write access ...' -ForegroundColor Cyan
& (Join-Path $PSScriptRoot 'verify-runtime.ps1') `
    -FilePath $exe `
    -GameDirectory $GameDirectory `
    -RequireMedium
if ($LASTEXITCODE -ne 0) {
    throw "Runtime verification failed (exit $LASTEXITCODE)."
}

if (-not $SkipSmoke) {
    $running = Get-Process -Name NLMCL -ErrorAction SilentlyContinue
    if ($running) {
        throw 'NLMCL is already running; close it before the smoke test.'
    }

    Write-Host 'Starting smoke process ...' -ForegroundColor Cyan
    $procId = 0
    try {
        $result = Invoke-CimMethod -ClassName Win32_Process -MethodName Create -Arguments @{
            CommandLine      = '"' + $exe + '"'
            CurrentDirectory = $destinationFull
        }
        if ($result.ReturnValue -ne 0) { throw "Win32_Process.Create returned $($result.ReturnValue)." }
        $procId = [int]$result.ProcessId
    }
    catch {
        Write-Warning "WMI launch failed ($($_.Exception.Message)); falling back to Start-Process."
        $p = Start-Process -FilePath $exe -WorkingDirectory $destinationFull -PassThru
        $procId = $p.Id
    }

    try {
        $deadline = (Get-Date).AddSeconds($SmokeTimeoutSeconds)
        $title = ''
        do {
            Start-Sleep -Milliseconds 500
            $p = Get-Process -Id $procId -ErrorAction SilentlyContinue
            if (-not $p) { throw 'Smoke process exited before a window appeared.' }
            $title = $p.MainWindowTitle
        } while (-not $title -and (Get-Date) -lt $deadline)

        if (-not $title) { throw "Smoke process $procId did not expose a window title within $SmokeTimeoutSeconds seconds." }
        Write-Host ("Smoke OK          : pid {0}, title '{1}'" -f $procId, $title) -ForegroundColor Green
    }
    finally {
        $p = Get-Process -Id $procId -ErrorAction SilentlyContinue
        if ($p) { Stop-Process -Id $procId -Force -ErrorAction SilentlyContinue }
    }
}

Write-Host ''
Write-Host 'Medium run folder ready.' -ForegroundColor Green
Write-Host "  exe: $exe"
Write-Host "  game: $GameDirectory"
Write-Host '  This folder is under artifacts\ and is intentionally not committed.'

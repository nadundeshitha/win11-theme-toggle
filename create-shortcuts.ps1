param(
    [switch]$Desktop,
    [switch]$StartMenu,
    [switch]$Remove
)

$ErrorActionPreference = 'Stop'
$projectDir = Split-Path -Parent $MyInvocation.MyCommand.Path
$exePath = Join-Path $projectDir 'Win11ThemeToggle.exe'

if (-not (Test-Path $exePath)) {
    throw "Win11ThemeToggle.exe not found. Run build.ps1 first."
}

if (-not $Desktop -and -not $StartMenu -and -not $Remove) {
    $Desktop = $true
    $StartMenu = $true
}

$desktopShortcut = Join-Path ([Environment]::GetFolderPath('Desktop')) 'Windows 11 Theme Toggle.lnk'
$startMenuShortcut = Join-Path ([Environment]::GetFolderPath('Programs')) 'Windows 11 Theme Toggle.lnk'

if ($Remove) {
    foreach ($path in @($desktopShortcut, $startMenuShortcut)) {
        if (Test-Path $path) {
            Remove-Item $path -Force
            Write-Host "Removed shortcut: $path"
        }
    }
    exit 0
}

$shell = New-Object -ComObject WScript.Shell

function New-Shortcut {
    param([string]$ShortcutPath)
    $sc = $shell.CreateShortcut($ShortcutPath)
    $sc.TargetPath = $exePath
    $sc.WorkingDirectory = $projectDir
    $sc.IconLocation = "$exePath,0"
    $sc.Description = 'Toggle Windows 11 Dark and Light Theme'
    $sc.Save()
    Write-Host "Created shortcut: $ShortcutPath"
}

if ($Desktop) { New-Shortcut -ShortcutPath $desktopShortcut }
if ($StartMenu) { New-Shortcut -ShortcutPath $startMenuShortcut }

param(
    [string]$UnityPath = 'D:\unity\6000.3.17f1\Editor\Unity.exe'
)

$ErrorActionPreference = 'Stop'
$projectRoot = Split-Path -Parent $PSScriptRoot
if (-not (Test-Path -LiteralPath $UnityPath -PathType Leaf)) {
    throw "Unity executable not found: $UnityPath"
}
$expectedVersion = [regex]::Match(
    (Get-Content -LiteralPath (Join-Path $projectRoot 'ProjectSettings\ProjectVersion.txt') -Raw),
    '(?m)^m_EditorVersion: (.+)$').Groups[1].Value.Trim()
$actualVersion = (Get-Item -LiteralPath $UnityPath).VersionInfo.ProductVersion.Split('_')[0]
if ($actualVersion -ne $expectedVersion) {
    throw "Unity version mismatch: expected $expectedVersion; selected $actualVersion."
}

# Keep existing global logs/cache intact. These overrides affect only this editor process.
$logDirectory = Join-Path $projectRoot 'Logs\Unity6Migration'
New-Item -ItemType Directory -Path $logDirectory -Force | Out-Null
$logPath = Join-Path $logDirectory ('Editor-' + (Get-Date -Format 'yyyyMMdd-HHmmss') + '-' + [guid]::NewGuid().ToString('N') + '.log')
$previousCacheRoot = $env:UPM_CACHE_ROOT
try {
    $env:UPM_CACHE_ROOT = Join-Path $projectRoot '.utmp\unity6-upm-cache'
    $arguments = '-projectPath "' + $projectRoot + '" -logFile "' + $logPath + '"'
    $editor = Start-Process -FilePath $UnityPath -ArgumentList $arguments -PassThru -WindowStyle Hidden
    Write-Host "Unity PID: $($editor.Id)"
    Write-Host "Editor log: $logPath"
}
finally {
    $env:UPM_CACHE_ROOT = $previousCacheRoot
}

param(
    [string]$UnityPath = "D:\unity\6000.3.17f1\Editor\Unity.exe",
    [ValidateSet("Both", "EditMode", "PlayMode")]
    [string]$TestPlatform = "Both",
    [int]$TimeoutSeconds = 900
)

$ErrorActionPreference = "Stop"

$projectRoot = Split-Path -Parent $PSScriptRoot
$resultDirectory = Join-Path $projectRoot "TestResults"
New-Item -ItemType Directory -Path $resultDirectory -Force | Out-Null

if (-not (Test-Path -LiteralPath $UnityPath -PathType Leaf)) {
    throw "Unity executable not found: $UnityPath"
}

$versionFile = Join-Path $projectRoot "ProjectSettings\ProjectVersion.txt"
$versionMatch = [regex]::Match((Get-Content -LiteralPath $versionFile -Raw), '(?m)^m_EditorVersion: (.+)$')
$expectedVersion = $versionMatch.Groups[1].Value.Trim()
$actualVersion = (Get-Item -LiteralPath $UnityPath).VersionInfo.ProductVersion.Split('_')[0]
if ([string]::IsNullOrWhiteSpace($expectedVersion) -or $actualVersion -ne $expectedVersion) {
    throw "Unity version mismatch: project requires $expectedVersion; selected editor is $actualVersion ($UnityPath)."
}

$minimumExpectedTests = @{
    EditMode = 18
    PlayMode = 9
}

function Invoke-UnityTestPlatform {
    param(
        [Parameter(Mandatory = $true)]
        [ValidateSet("EditMode", "PlayMode")]
        [string]$Platform
    )

    $resultPath = Join-Path $resultDirectory "$Platform-results.xml"
    $logPath = Join-Path $resultDirectory "$Platform.log"
    Remove-Item -LiteralPath $resultPath -Force -ErrorAction SilentlyContinue
    Remove-Item -LiteralPath $logPath -Force -ErrorAction SilentlyContinue

    # EditMode 可无图形运行；PlayMode 需要真实图形设备，否则场景中的
    # RenderTexture 在 NullGfxDevice 下创建失败并被测试框架视为错误。
    $graphicsArgument = if ($Platform -eq 'EditMode') { '-nographics ' } else { '' }
    $arguments = '-batchmode ' + $graphicsArgument +
        '-projectPath "' + $projectRoot + '" ' +
        '-runTests -testPlatform ' + $Platform + ' ' +
        '-testResults "' + $resultPath + '" ' +
        '-logFile "' + $logPath + '"'

    Write-Host "Running $Platform tests..."
    $process = Start-Process -FilePath $UnityPath -ArgumentList $arguments -PassThru -WindowStyle Hidden
    $startedAt = Get-Date
    $resultObservedAt = $null
    $stoppedAfterResult = $false

    while (-not $process.HasExited) {
        if ((Test-Path -LiteralPath $resultPath -PathType Leaf) -and $null -eq $resultObservedAt) {
            $resultObservedAt = Get-Date
        }

        if ($null -ne $resultObservedAt -and ((Get-Date) - $resultObservedAt).TotalSeconds -ge 30) {
            Write-Warning "Unity did not exit within 30 seconds after writing $Platform results. Stopping PID $($process.Id)."
            Stop-Process -Id $process.Id -Force
            $stoppedAfterResult = $true
            break
        }

        if (((Get-Date) - $startedAt).TotalSeconds -ge $TimeoutSeconds) {
            Stop-Process -Id $process.Id -Force
            throw "$Platform exceeded the timeout of $TimeoutSeconds seconds. Log: $logPath"
        }

        Start-Sleep -Seconds 1
    }

    $process.WaitForExit()
    $exitCode = $null
    if (-not $stoppedAfterResult) {
        $exitCode = $process.ExitCode
    }

    if (-not (Test-Path -LiteralPath $resultPath -PathType Leaf)) {
        throw "$Platform did not produce a result file. Unity exit code: $exitCode; log: $logPath"
    }

    [xml]$document = Get-Content -LiteralPath $resultPath -Raw -Encoding UTF8
    $testRun = $document.'test-run'
    $total = [int]$testRun.total
    $passed = [int]$testRun.passed
    $failed = [int]$testRun.failed
    $inconclusive = [int]$testRun.inconclusive
    $minimum = $minimumExpectedTests[$Platform]

    Write-Host "$Platform`: total $total, passed $passed, failed $failed, inconclusive $inconclusive"

    if ($total -lt $minimum) {
        throw "$Platform discovered $total tests, fewer than the expected minimum of $minimum. Result: $resultPath"
    }

    if ($failed -gt 0 -or $inconclusive -gt 0) {
        throw "$Platform has failed or inconclusive tests. Result: $resultPath; log: $logPath"
    }

    if (-not $stoppedAfterResult -and $exitCode -ne 0) {
        throw "$Platform results passed, but Unity exited with code $exitCode. Log: $logPath"
    }
}

# batchmode 退出时会用测试结束状态覆盖编辑器的上次打开场景记录，导致下次打开落到空场景。
# 测试前保存该文件，结束后原样恢复。
$lastSceneSetupPath = Join-Path $projectRoot "Library\LastSceneManagerSetup.txt"
$lastSceneSetupBytes = if (Test-Path -LiteralPath $lastSceneSetupPath -PathType Leaf) { [IO.File]::ReadAllBytes($lastSceneSetupPath) }

try {
    if ($TestPlatform -eq "Both" -or $TestPlatform -eq "EditMode") {
        Invoke-UnityTestPlatform -Platform "EditMode"
    }

    if ($TestPlatform -eq "Both" -or $TestPlatform -eq "PlayMode") {
        Invoke-UnityTestPlatform -Platform "PlayMode"
    }
}
finally {
    if ($null -ne $lastSceneSetupBytes) {
        [IO.File]::WriteAllBytes($lastSceneSetupPath, $lastSceneSetupBytes)
    }
}

Write-Host "All Unity tests passed. Results: $resultDirectory"

param([string]$UnityPath)

$ErrorActionPreference = 'Stop'
$project = Split-Path -Parent $PSScriptRoot
if (-not $UnityPath) {
    $version = (Get-Content -LiteralPath "$project/ProjectSettings/ProjectVersion.txt" -First 1) -replace '^m_EditorVersion:\s*', ''
    $UnityPath = Join-Path $env:ProgramFiles "Unity/Hub/Editor/$version/Editor/Unity.exe"
}
if (-not (Test-Path -LiteralPath $UnityPath -PathType Leaf)) {
    throw "Unity が見つかりません。-UnityPath で Unity.exe を指定してください。"
}

$results = Join-Path $project ("TestResults/" + (Get-Date -Format 'yyyyMMdd-HHmmss-fff'))
New-Item -ItemType Directory -Path $results | Out-Null
Write-Host "出力先 $results"
$failed = @()
foreach ($mode in 'EditMode', 'PlayMode') {
    $xml = Join-Path $results "$mode.xml"
    $log = Join-Path $results "$mode.log"
    $arguments = @(
        '-batchmode', '-projectPath', ('"{0}"' -f $project),
        '-runTests', '-testPlatform', $mode, '-testFilter', 'ggw.DebugMenu.Tests',
        '-testResults', ('"{0}"' -f $xml), '-logFile', ('"{0}"' -f $log)
    )
    $editor = Start-Process -FilePath $UnityPath -ArgumentList $arguments -PassThru -WindowStyle Hidden
    $editor.WaitForExit()
    if (-not (Test-Path -LiteralPath $xml)) {
        throw "$mode の結果がありません。Unity の終了コード $($editor.ExitCode) を確認してください。ログ $log"
    }
    $run = ([xml](Get-Content -LiteralPath $xml -Raw)).'test-run'
    Write-Host "$mode  成功 $($run.passed) / $($run.total)  失敗 $($run.failed)  スキップ $($run.skipped)"
    if ($editor.ExitCode -ne 0 -or $run.result -ne 'Passed' -or [int]$run.total -eq 0 -or $run.total -ne $run.passed) {
        $failed += $mode
        foreach ($case in $run.SelectNodes('//test-case[@result!="Passed"]')) {
            Write-Host $case.fullname $case.failure.message.InnerText
        }
    }
}
if ($failed.Count -gt 0) {
    throw "$($failed -join ', ') で全件成功を確認できませんでした。結果とログは $results にあります。"
}

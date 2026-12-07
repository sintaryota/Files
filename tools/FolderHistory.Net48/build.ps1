# Folder History（.NET Framework 4.8 版）をビルドし、持ち出し用のフォルダに exe を置きます。
# できた exe は、Windows 10（1903 以降）/ 11 なら、インストールも管理者権限も無しで動きます。
#
#   powershell -ExecutionPolicy Bypass -File tools\FolderHistory.Net48\build.ps1
#
#   -Output <フォルダ>  出力先（既定: %USERPROFILE%\FolderHistory-portable）
#   -SkipTests          テストを実行しない
param(
    [string]$Output = (Join-Path $env:USERPROFILE 'FolderHistory-portable'),
    [switch]$SkipTests
)

$ErrorActionPreference = 'Stop'

$repo = (Resolve-Path (Join-Path $PSScriptRoot '..\..')).Path
$project = Join-Path $repo 'tools\FolderHistory.Net48'
$bin = Join-Path $project 'bin\Release\net48'

function Step($text) { Write-Host "`n=== $text ===" -ForegroundColor Cyan }

function Check($text) {
    if ($LASTEXITCODE -ne 0) { throw "$text に失敗しました（終了コード $LASTEXITCODE）。上のメッセージを確認してください。" }
}

if (-not $SkipTests) {
    Step 'テストを実行'
    dotnet test (Join-Path $repo 'tests\FolderHistory.Net48.Tests')
    Check 'テスト'
}

Step 'ビルド（.NET Framework 4.8）'
dotnet build $project -c Release
Check 'ビルド'

Step "持ち出し用のフォルダに配置: $Output"
New-Item -ItemType Directory -Path $Output -Force | Out-Null
foreach ($name in 'FolderHistory.exe', 'FolderHistory.exe.config') {
    $file = Join-Path $bin $name
    if (Test-Path $file) {
        Copy-Item $file $Output -Force
    }
}
Copy-Item (Join-Path $project 'README.md') $Output -Force

Write-Host "`n完了しました。" -ForegroundColor Green
Write-Host "フォルダ: $Output"
Write-Host 'このフォルダを丸ごと持ち出し、FolderHistory.exe を起動してください。'

# Folder History をビルドして、このユーザーにインストールし、起動します。管理者権限は要りません。
#
#   powershell -ExecutionPolicy Bypass -File tools\FolderHistory\deploy.ps1
#
#   -SkipTests  テストを実行しない
#   -NoStart    インストール後に起動しない
param(
    [switch]$SkipTests,
    [switch]$NoStart
)

$ErrorActionPreference = 'Stop'

$repo = (Resolve-Path (Join-Path $PSScriptRoot '..\..')).Path
$staging = Join-Path $repo 'tools\FolderHistory\bin\publish'
$installDir = Join-Path $env:LOCALAPPDATA 'Programs\FolderHistory'
$exe = Join-Path $installDir 'FolderHistory.exe'
$shortcut = Join-Path $env:APPDATA 'Microsoft\Windows\Start Menu\Programs\Folder History.lnk'

function Step($text) { Write-Host "`n=== $text ===" -ForegroundColor Cyan }

function Check($text) {
    if ($LASTEXITCODE -ne 0) { throw "$text に失敗しました（終了コード $LASTEXITCODE）。上のメッセージを確認してください。" }
}

if (-not $SkipTests) {
    Step 'テストを実行'
    dotnet test (Join-Path $repo 'tests\Files.History.Tests')
    Check 'テスト'
}

# The exe is built in a staging folder first, so a running or scanned copy in the install folder cannot break the build.
Step "配布用の exe を作成: $staging"
if (Test-Path $staging) { Remove-Item $staging -Recurse -Force }
dotnet publish (Join-Path $repo 'tools\FolderHistory') -c Release -r win-x64 --self-contained false -p:PublishSingleFile=true -o $staging
Check '配布用の exe の作成'

Step '動いている Folder History を終了'
$running = Get-Process FolderHistory -ErrorAction SilentlyContinue
if ($running) {
    $running | Stop-Process -Force
    $running | Wait-Process -Timeout 10 -ErrorAction SilentlyContinue
}

Step "インストール: $installDir"
New-Item -ItemType Directory -Path $installDir -Force | Out-Null
$copied = $false
for ($attempt = 1; $attempt -le 5 -and -not $copied; $attempt++) {
    try {
        Copy-Item (Join-Path $staging '*') $installDir -Recurse -Force
        $copied = $true
    }
    catch {
        Write-Host "  コピーできませんでした（$attempt 回目）。2 秒後にやり直します: $($_.Exception.Message)" -ForegroundColor Yellow
        Start-Sleep -Seconds 2
    }
}
if (-not $copied) { throw "インストール先にコピーできませんでした。Folder History を終了してから、もう一度実行してください。" }

Step 'スタートメニューにショートカットを作成'
$link = (New-Object -ComObject WScript.Shell).CreateShortcut($shortcut)
$link.TargetPath = $exe
$link.WorkingDirectory = $installDir
$link.Description = 'Folder History'
$link.Save()

if (-not $NoStart) {
    Step '起動'
    Start-Process $exe
}

Write-Host "`n完了しました。" -ForegroundColor Green
Write-Host "exe: $exe"
Write-Host 'スタートメニューで「Folder History」と入力すると起動できます。'

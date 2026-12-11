# Folder History（.NET Framework 4.8 版）

履歴フォルダを自動で表示する、小さな常駐アプリです。`tools/FolderHistory`（.NET 10 版）と同じ機能を、**Windows に最初から入っている .NET Framework 4.8** で動くように作り直したものです。

## 管理者権限のないPCで使う

- **インストール不要**です。`FolderHistory.exe`（と `FolderHistory.exe.config`）を好きなフォルダに置いて起動します。
- **管理者権限は要りません。** 管理者権限を求めない設定（asInvoker）で作っています。
- 動く Windows: Windows 10（1903 以降）、Windows 11。どちらも .NET Framework 4.8 が最初から入っています。
- ネットや USB で持ち込んだ exe は、Windows がブロックすることがあります。exe を右クリック →「プロパティ」→「許可する（ブロックの解除）」にチェックを入れます。
- 会社のPCで、許可されていない exe の実行が禁止されている場合（AppLocker など）は、動きません。

## 作り方（.NET SDK のあるPCで）

```
powershell -ExecutionPolicy Bypass -File tools\FolderHistory.Net48\build.ps1
```

テストとビルドのあと、`%USERPROFILE%\FolderHistory-portable` に exe が置かれます。このフォルダを丸ごと持ち出してください。

## .NET 10 版との違い

| 項目 | .NET 10 版 | この版 |
|---|---|---|
| 必要なもの | .NET 10 デスクトップ ランタイム | なし（Windows に入っている .NET Framework 4.8） |
| exe の大きさ | 数MB（ランタイム別） | 数百KB |
| 高 DPI | モニターごとに調整 | システムの DPI に合わせる（モニター間を動かすと、少しぼやけることがある） |
| 機能 | 同じ | 同じ |

履歴と設定は、両方の版で**同じ場所・同じ形式**（`%LOCALAPPDATA%\FolderHistory`）です。同じPCで両方を使っても、同じ履歴が見えます。同時に起動できるのは、どちらか1つです。

## 使い方

使い方、ツールバー、ショートカット（`Ctrl + Alt + H` など）は、.NET 10 版と同じです。

ツリーの作り方（ドライブ直下・ユーザーフォルダ直下より下で合流するところを親にする、ドライブごとの背景色、ドライブ順の並び、アクティブ時に最近使った10件の経路だけを開く）も同じです。

表示する件数などは、ツールバーの「設定…」から変えられます。exe を作り直したり、持ち込み直したりする必要はありません。`tools/FolderHistory/README.md` を見てください。

## ライセンス

MIT License。Copyright (c) koji inoguchi(nagasaki)。

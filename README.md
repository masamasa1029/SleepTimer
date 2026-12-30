# SleepTimer

画面付きスリープタイマーです。C# + Windows Forms (.NET Framework 4.x) の単一exeで、
追加のランタイムやインストールは不要です。

![SleepTimerの画面](docs/screenshot.png)

## ダウンロード

[Releases](https://github.com/masamasa1029/SleepTimer/releases) から
`SleepTimer.exe` をダウンロードして、そのまま実行できます。
Windows 10 / 11 標準の .NET Framework 4.x で動作します。

## 使い方

| コマンド | 動作 |
| --- | --- |
| `SleepTimer.exe` | 画面を開きます (30分が入った状態) |
| `SleepTimer.exe 30` | 画面を開いて30分のカウントダウンをすぐ始めます |
| `SleepTimer.exe 0.5 --dry-run` | 30秒のテスト。実際にはスリープせず、終わると画面が閉じます |
| `SleepTimer.exe 30 --console` | 画面を出さず、コンソール表示でカウントダウンします。Ctrl+Cでキャンセルできます |
| `SleepTimer.exe --help` | 使い方を表示します |

分数は小数も指定できます (例: `0.5` で30秒)。
スリープは休止状態 (ハイバネーション) ではなく、通常のスリープです。
復帰イベントは無効化していないので、タスクスケジューラ等による復帰はそのまま効きます。

画面では分数の入力、10分・30分・60分・90分のプリセット、残り時間と経過時間の表示、
進捗バー、テスト用チェック、最前面チェックが使えます。

## ビルド

Windows標準のC#コンパイラ (csc.exe) でビルドします。Visual Studioや.NET SDKは不要です。

```bat
build.bat
```

`SleepTimer.exe` が生成されます。ソースはC# 5の範囲で書いてあるため、
.NET Framework付属のcsc.exeでそのままコンパイルできます。
GitHub Actionsの手動実行 (Run workflow) でもビルドできます。

## ライセンス

[MIT License](LICENSE)

# AGENTS.md — AnalogLink

AI エージェント向けの入口です。人向けの入口は [CONTRIBUTING.md](CONTRIBUTING.md) で、
仕組みとコードの構成もそこにあります。作業の前に両方を読んでください。

## 基本情報

| 項目 | 値 |
|---|---|
| Mod 表示名 / ID | `AnalogLink` / `8704842d-35ff-4973-9d51-55db5d3c3c75`（変更しない） |
| ルート名前空間 | `AnalogLink` |
| 対象 Besiege | 1.9.1（Unity 5.4 / Mono / C# 6 / .NET 3.5） |
| 置き場所 | リポジトリは `Besiege_Data/Mods/` の下（参照 DLL を相対パスで探す） |
| ビルド | `MSBuild.exe .\src\AnalogLink.sln /p:Configuration=Release /nologo /v:minimal` |
| 成果物 | `.\AnalogLink\AnalogLink.dll`（ビルド後に自動コピー） |
| IL 検査 | `powershell -File .\tools\ilscan.ps1`（OK なら `IL scan OK`） |
| 実機ログ | `Besiege_Data\output_log.txt` |
| デバッグ | ゲーム内コンソールで `analoglink`（シミュ中の変数の値を表示） |

## 必須規則

- C# 6、.NET 3.5 サブセット、Unity 5.4 を前提にする。`Task`、`async` / `await`、C# 7 以降の構文は使わない。
- Besiege が読み込み時に拒否する API を使わない（`System.Reflection`、`System.IO`、`System.Net`、`System.Xml`、
  `System.Environment`、`InternalModding.*` など）。一覧は `tools/ilscan.ps1` にある。ビルドのたびに IL 検査を通す。
- ファイル I/O が必要なら `Modding.ModIO` を使う。Unity API はメインスレッドだけで呼ぶ。
- `Update` / `FixedUpdate` で不要な割り当てや毎フレームのログを出さない。
- イベント購読と解除、生成と破棄、開始と停止を対にする。
- SP、MP ホスト、MP クライアント、MP ローカルシミュレーションを区別する。
- 次は互換契約なので変えない: Mod の ID、マッパーキー（`al-analog` / `al-min` / `al-max`）、ネットワークメッセージの形式と作成順。
- アナログ出力を使わないマシンは本体と完全に同じ動きにする。保存データ（ビルド側のブロック）には書き込まない。
- 本体のデコンパイル結果や、他 Mod のコード・素材をリポジトリに入れない。

## 作業の進め方

1. [CONTRIBUTING.md](CONTRIBUTING.md) の「仕組み」と、関係するソースを読む。
2. 実装し、ビルドと IL 検査を通す。
3. ゲームで確認できたこと・できなかったこと（特に MP）を分けて報告する。

コミット、push、公開は依頼された場合だけ行います。

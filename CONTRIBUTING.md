# AnalogLink への貢献

貢献を歓迎します。バグ報告・提案は Issue へ、修正はプルリクエストへお願いします。
コードを書かない貢献（テスト結果の報告、アイコンや画像、UI のデザイン案）も大歓迎です。

## 特に手伝ってほしいこと

| 分野 | 内容 |
|---|---|
| テスト | 実機で未確認のブロックを試し、期待どおり動くか Issue で報告する（下の「確認の仕方」）。MP での確認も歓迎 |
| UI | シミュ中に変数の値を見るモニター、マッパーの改善 |
| アイコン・画像 | Mod のアイコン、ワークショップ用の画像 |
| 機能 | Mod ブロック（Steering / Spinning モジュール）の比例制御 |

着手する前に、同じ作業をしている人がいないか Issue で一声かけてください。

## 開発環境

- Besiege 1.9.1（Steam 版）
- Visual Studio 2022 または Build Tools for Visual Studio 2022（MSBuild）と .NET Framework 3.5 の参照アセンブリ
- Windows PowerShell 5.1（`tools/` のスクリプト用）

リポジトリは **`Besiege/Besiege_Data/Mods/` の下に clone してください**。
ビルドが、Besiege 本体の DLL（`Besiege_Data/Managed/`）を相対パスで探します。
別の場所に置くときは、環境変数 `BESIEGE_GAME_ASSEMBLIES` と `BESIEGE_UNITY_ASSEMBLIES` に `Managed\` フォルダのパスを入れてください。

```powershell
cd "<Steam>\steamapps\common\Besiege\Besiege_Data\Mods"
git clone <このリポジトリの URL> "AnalogLink Project"
```

## ビルドと確認

```powershell
& "<Visual Studio のインストール先>\MSBuild\Current\Bin\MSBuild.exe" .\src\AnalogLink.sln /p:Configuration=Release /nologo /v:minimal
powershell -File .\tools\ilscan.ps1   # Besiege が拒否する API を使っていないかの検査。IL scan OK なら通過
```

ビルドすると `AnalogLink/AnalogLink.dll` にコピーされ、Besiege がその Mod として読み込みます。

### 確認の仕方

- ゲーム内のコンソールで `analoglink` と入力すると、シミュ中のマシンの変数の値が表示されます。
- 本体のログ `Besiege_Data/output_log.txt` に `[AnalogLink]` で始まる行やエラーが出ていないか確認してください。
- 報告や PR には、確認した環境（SP / MP ホスト / MP クライアント / ローカルシミュ）を書いてください。

## 仕組み

1. **出力**: アナログ出力をオンにしたブロックは、シミュ用のコピーだけ本体の ON/OFF 発信を止め、
   代わりに測った値を 0〜1 にして変数に書きます。保存データ（ビルド側のブロック）には触りません。
2. **バス**: シミュ開始時、マシンごとに「変数名 → 値」の表（`AnalogBus`）を作ります。
   毎 FixedUpdate に「出力の読み取り → ゲートの評価（依存順）→ 入力への反映」をこの順で行います。
3. **入力**: アナログの変数を使っているキーだけを、ブロックごとの規則で動かします。
   本体が毎フレーム上書きする状態は、シミュ用のコピーだけトグル設定などを切り替えて回避しています。
4. **MP**: バスは物理を担当する側でだけ動きます。カーソル・カメラモードの角度計だけ、
   クライアントが自分の視点方向を約 20Hz でホストへ送ります（`Net/CursorSync.cs`）。

| 場所 | 中身 |
|---|---|
| `src/AnalogLink/Mod.cs` | 入口。イベント購読とコンソールコマンド |
| `src/AnalogLink/Core/` | バス、ルーター（シミュ開始時の組み立て）、キーの扱い、マッパーの追加 |
| `src/AnalogLink/Sources/` | 出力側（ブロックごとの値の読み取り、ゲートのファジー論理） |
| `src/AnalogLink/Sinks/` | 入力側（比例・強さ・しきい値）。ブロックと規則の対応は `SinkKinds.cs` |
| `src/AnalogLink/Net/` | MP の視点方向の送受信 |

### 変えてはいけないもの

- Mod の ID（`AnalogLink/Mod.xml`）、マッパーキー（`al-analog` / `al-min` / `al-max`）。保存済みのマシンが読めなくなります。
- ネットワークメッセージの形式と作成順。異なる版同士で MP が壊れます。
- アナログ出力を使わないマシンが本体と同じ動きをすること。

## コードの決まり

- C# 6、.NET 3.5 のサブセット、Unity 5.4。`async` / `await` や C# 7 以降の構文は使えません。
- Besiege が読み込み時に拒否する API（`System.Reflection`、`System.IO` など）は使えません。IL 検査を必ず通してください。
- `FixedUpdate` などの毎フレーム処理で、不要な割り当てやログを出さないでください。
- Besiege 本体のデコンパイル結果や、他の Mod のコード・素材をリポジトリに入れないでください。

## プルリクエスト

1. 大きな変更は、先に Issue で相談してください。
2. PR の説明に、何をなぜ変えたかと、確認したこと（ビルド・IL 検査・ゲーム内の確認、MP を確認したかどうか）を書いてください。
3. PR テンプレートの「貢献の条件」に同意してください。取り込んだ貢献は [LICENSE](LICENSE) 第12条の条件で受け取ります。

## ライセンス

AnalogLink は [Slime Fair Play License 1.0](LICENSE) で提供されています。オープンソースライセンスではありません。

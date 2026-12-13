# AnalogLink

Besiegeのロジック（変数）を、ON/OFFじゃなくて0〜1のアナログ値で扱えるようにするModです。
高度計とか角度計の値を変数に流して、ステヒンとかコグとかピストンをその値に合わせて動かせます。

対象はBesiege 1.9.1で、マルチでも動くようにしてあります。

## 先に言っておくと

このModは、AIを使ってとりあえず作ったものです。「実際に使いやすいか」とかは何も考えてなくて、「とりあえず動くこと」だけを考えて作りました。
なので、今の仕様はほぼ仮です。

たとえばタイマーは、今は針が回っている間に出力が0→1と変わっていくんですが、正直それがあんまり使いやすいとは思えないです。
角度計とかも、実際のBesiegeのプレイシーンを考えると、もうちょっと仕組みを考えた方がいいと思うし、設定もいろいろ増やした方がいいのかも～とか思ってます。
ほかのブロックも大体そんな感じです。

あと、まだ試せていないブロックもたくさんあります。UIもアイコンもまだ何もないです。

## 使い方

1. 計測ブロックやロジックゲートのマッパーで、いつもどおり変数を発信するように設定して、「Analog Output」をオンにします
2. 動かしたいブロックのキーに、同じ変数名を入れます
3. シミュを始めると、変数の値（0〜1）に合わせてブロックが動きます

Analog Outputを使っていないマシンは、バニラと全く同じ動きになります（のはず）。

### 値を出す側

- 高度計・速度計・ロープ計測: 追加されるスライダー「Analog 0 at」「Analog 1 at」の範囲を0〜1にします
- 角度計: 開始角〜終了角を0〜1にします。カーソルやカメラのモードでも動きます
- センサー: 何かが近いほど1に近づきます
- タイマー: 上に書いたとおり、待ち時間の間に0→1に変わります
- 燃料計: 残量の割合です
- ロジックゲート: ファジー論理っぽく動きます（ANDは小さい方、ORは大きい方、NOTは1−A、とか）

同じ変数に複数のブロックが書くと、大きい方の値になります。普通の（デジタルの）発信がONの間は1扱いです。

### 値を受ける側

- ステヒン・舵・グリッドフィン・コグ類・ピストンとかは、値に合わせて角度とか速さとか伸びが変わります
- スラスターとかバルーンとか、強さのスライダーがあるブロックは、強さが値に合わせて変わります
- それ以外（Modブロックも含む）は、0.5を超えたらONになります

ステヒンは、片方のキーだけに変数を入れると0で反対側のリミット、0.5で真ん中、1でそのキー側のリミットに向きます。
両方のキーに入れたら「右−左」です。ここもたぶん変えます。

## これからやりたいこと

- 実際に遊んでみてのテスト
- 仕様をちゃんと考え直す（タイマーとか角度計とか）
- UI（変数の値が見えるやつとか、設定まわりとか）
- アイコンとか見た目まわり

## 一緒に作ってくれる人を探してます

テストしてくれる人、仕様のアイデアをくれる人、UIを作れる人、アイコンや画像を描ける人、誰でも大歓迎です！
バグ報告やアイデアは[Issues](../../issues)に気軽にどうぞ。コードを触ってくれる場合は、先に[CONTRIBUTING.md](CONTRIBUTING.md)を見てもらえると助かります。

## ライセンス

[Slime Fair Play License 1.0](LICENSE)（SFPL）です。作品ごとの情報は[NOTICE](NOTICE)に書いてあります。
オープンソースライセンスではないので、改変版やフォークを配布するときの条件とかはLICENSEを見てください。

---

## English

AnalogLink lets Besiege logic variables carry analog values (0–1) instead of just on/off.
Turn on "Analog Output" in a sensor's or logic gate's mapper and put the same variable name on another block's key. Steering hinges, cogs, pistons and so on will then follow the value.

Heads up: I made this with AI, and the only goal was to get it working. I didn't think about whether it's actually nice to use.
For example, the timer currently ramps its output while the hand is turning, which I don't think is very useful. The anglometer and others probably need a rethink for real Besiege play, plus more settings.
Lots of blocks are still untested, and there's no UI or icon yet.

Anyone who wants to help is very welcome: testing, ideas, UI, icons, anything! Feel free to open an [issue](../../issues).

License: [Slime Fair Play License 1.0](LICENSE). It's not an open-source license. See [NOTICE](NOTICE).

---
<div align="center">
<sub>開発: EEX-slime</sub>
<br>
<sub>BESIEGE © Spiderling Studios</sub>
</div>

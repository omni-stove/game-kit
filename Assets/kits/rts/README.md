# Real-Time Strategy Kit (`com.omnistove.game-kit.rts`)

リアルタイムストラテジーのキット。

## 導入

`Packages/manifest.json` の `dependencies` に足す。`#` の後ろはタグか SHA にする。

```json
"com.omnistove.game-kit.rts": "https://github.com/omni-stove/game-kit.git?path=/Assets/kits/rts#v0.1.0"
```

## 声で遊ぶ

1. 空のシーンの GameObject に `Rts.Runtime.Bootstrap`、`Rts.Runtime.VoiceControl`、認識器を付ける。認識器は `WhisperSpeechRecognizer` か、試すだけなら `FixedSpeechRecognizer` にする。声の欄の見た目を替えるときは、`VoiceView` を継いだ部品を持つ Prefab を `VoiceControl` の欄に入れる。
2. `FixedSpeechRecognizer` の文に「ブラボー、橋へ行け」を入れる。
3. Play する。画面の上に押して話すキーの案内が出る。
4. V を押している間 話し、離す。聞き取った文と命令の行が出て、兵が橋へ向かう。
5. 声の欄の文言は `rts.voice.hud.` から始まるキーで、ゲームの文言データに置く。

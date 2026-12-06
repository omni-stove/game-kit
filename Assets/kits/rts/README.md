# Real-Time Strategy Kit (`com.omnistove.game-kit.rts`)

リアルタイムストラテジーのキット。Game Kit (`com.omnistove.game-kit`) の上に乗る。

## 導入

`Packages/manifest.json` の `dependencies` に、core の後に足す。`#` の後ろはタグか SHA にする。

```json
"com.omnistove.game-kit": "https://github.com/omni-stove/game-kit.git?path=/Assets/kits/core#v0.2.0",
"com.omnistove.game-kit.rts": "https://github.com/omni-stove/game-kit.git?path=/Assets/kits/rts#v0.1.0"
```

## 声の命令をつなぐ

1. 試合を作った後に、遊ぶ陣営と言語で `VoiceCommander` を作り、試合の `Battle` と `RtsEconomy` を渡す。
2. 認識した文を `Hear` に渡す。マウスや Ctrl+数字で班・地点・建物を選んだら、`NoteSquad`・`NoteTarget`・`NoteBuilding` を呼ぶ。
3. `Game.Advance` の後に毎回 `Update` を呼び、`VoiceReplySpeech.SayAll` で返事を字幕と声に流す。
4. 言い回しや班の読みを替えるときは、`Resources/Rts/voice.json` を写して書き換える。

## 確かめる

- `dotnet test dotnet/Rts.Core.Tests`
- Unity の Test Runner の EditMode で `Rts.Core.Tests`・`Rts.Tests`

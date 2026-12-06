# Real-Time Strategy Kit (`com.omnistove.game-kit.rts`)

リアルタイムストラテジーのキット。Game Kit (`com.omnistove.game-kit`) の上に乗る。

## 導入

`Packages/manifest.json` の `dependencies` に、core の後に足す。`#` の後ろはタグか SHA にする。

```json
"com.omnistove.game-kit": "https://github.com/omni-stove/game-kit.git?path=/Assets/kits/core#v0.2.0",
"com.omnistove.game-kit.rts": "https://github.com/omni-stove/game-kit.git?path=/Assets/kits/rts#v0.1.0"
```

## 遊ぶ

1. 空のシーンに空の GameObject を置き、`Rts.Runtime.Bootstrap` を付けて Play する。
2. 左ドラッグで自分のユニットを枠で囲んで選ぶ。クリックで 1 体、同じユニットをダブルクリックで画面に見えている同じ種類を選ぶ。Shift を押しながらだと選択に足す。
3. 右クリックで命令する。地面なら隊形で移動、見えている敵なら攻撃、資源なら作業員が採集する。Shift を押しながらだと命令を後ろに足す。
4. A を押してから左クリックで、敵を攻撃しながら移動する。P で巡回、H でその場を守る、S で止まる、Esc で取り消す。
5. 作業員を選んで B を押すと建物の影が出る。B をもう一度押すと建物が替わり、左クリックで置く。建物をクリックして T を押すとユニットを作り、右クリックで集合地点を決める。
6. Ctrl と数字で選んだユニットを組に覚え、数字で呼び出す。
7. 矢印キーか画面の端で地図を動かし、Q と E で回し、ホイールで寄る。左下のミニマップをクリックするとそこへ動き、右クリックするとそこへ命令する。
8. Console に `[Rts]` のログが出る。

## 声で遊ぶ

1. `Rts.Runtime.Bootstrap` と同じ GameObject に `Rts.Runtime.VoiceControl` を付ける。認識器 (whisper の `WhisperSpeechRecognizer`、試すだけなら `FixedSpeechRecognizer` に流す文を書いた物) も同じ GameObject に付ける。
2. Play すると、画面の上に押して話すキーの案内が出る。始めの作業員はアルファ班、兵はブラボー班に入っている。Ctrl と数字で組んだ組は、同じ数字の班になる。
3. V を押している間に「ブラボー、橋へ行け」のように話して離す。押している間は赤い印が、聞き取っている間は黄色い印が出る。
4. 聞き取った文と、どの班がどこへ行くかが出て、その班と行き先が地図とミニマップで光る。班の返事が画面の下に字幕で出る。分からない言い方なら、訳が赤く出てユニットは動かない。
5. 欄の文は `Resources/Rts/voice.json` の班と目印の nameKey と、`rts.voice.hud.` で始まるキーを文言の表に書いて替える。欄の見た目は `VoiceView` を付けた Prefab を、返事の声は文言キーごとの素材を `VoiceControl` の欄に入れて替える。

## 声の命令をつなぐ

1. 試合を作った後に、遊ぶ陣営と言語で `VoiceCommander` を作り、試合の `Battle` と `RtsEconomy` を渡す。
2. 認識した文を `Hear` に渡す。マウスや Ctrl+数字で班・地点・建物を選んだら、`NoteSquad`・`NoteTarget`・`NoteBuilding` を呼ぶ。
3. `Game.Advance` の後に毎回 `Update` を呼び、`VoiceReplySpeech.SayAll` で返事を字幕と声に流す。
4. 言い回しや班の読みを替えるときは、`Resources/Rts/voice.json` を写して書き換える。

## 確かめる

- `dotnet test dotnet/Rts.Core.Tests`
- Unity の Test Runner の EditMode で `Rts.Core.Tests`・`Rts.Tests`

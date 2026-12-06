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

## 声の命令をつなぐ

1. 試合を作った後に、遊ぶ陣営と言語で `VoiceCommander` を作り、試合の `Battle` と `RtsEconomy` を渡す。
2. 認識した文を `Hear` に渡す。マウスや Ctrl+数字で班・地点・建物を選んだら、`NoteSquad`・`NoteTarget`・`NoteBuilding` を呼ぶ。
3. `Game.Advance` の後に毎回 `Update` を呼び、`VoiceReplySpeech.SayAll` で返事を字幕と声に流す。
4. 言い回しや班の読みを替えるときは、`Resources/Rts/voice.json` を写して書き換える。

## 確かめる

- `dotnet test dotnet/Rts.Core.Tests`
- Unity の Test Runner の EditMode で `Rts.Core.Tests`・`Rts.Tests`

# RPG Kit (`com.omnistove.game-kit.rpg`)

ロールプレイングゲームのキット。Game Kit (`com.omnistove.game-kit`) の上に乗る。

## 導入

`Packages/manifest.json` の `dependencies` に、core の後に足す。`#` の後ろはタグか SHA にする。

```json
"com.omnistove.game-kit": "https://github.com/omni-stove/game-kit.git?path=/Assets/kits/core#v0.2.0",
"com.omnistove.game-kit.rpg": "https://github.com/omni-stove/game-kit.git?path=/Assets/kits/rpg#v0.1.0"
```

## フィールドを歩く

1. 空のシーンに GameObject を置き、`Rpg.Runtime.Bootstrap` を付けて Play する。
2. WASD か矢印キー (ゲームパッドは左スティックか十字キー) で 1 マスずつ歩く。
3. 人や看板の方を向いて Enter・Space・E (ゲームパッドは南のボタン) を押すと話しかけ、同じボタンで台詞を送る。宝箱の方を向いて押すと開ける。
4. マップの端の出口を踏むと、隣のマップに移る。

## 戦闘とメニューの画面を試す

1. メニューの `Tools/Game Kit/RPG/Build Screen Trial Scene` でシーンを組む。`Assets/Rpg/Scenes/ScreenTrial.unity` に保存される。
2. Play すると戦闘が始まる。決着の後は店のメニューが開き、メニューを閉じると次の戦闘が始まる。全滅したときは宿のメニューが開く。

## 戦闘とメニューの画面を自分のゲームに差し込む

1. `Game.Modes` に `BattleMode` と `MenuMode` を差し込み、`BattleScreen.Begin` と `MenuScreen.Begin` にそれぞれのモードを渡す。
2. 毎フレーム、今のモードの画面の `Tick` に操作を渡す。
3. 画面の見た目を替えるなら、`BattleView`・`MenuView` を継いだ部品を Prefab にし、`BattleScreen`・`MenuScreen` の View Prefab の欄に入れる。敵の絵は `BattleScreen` の Look の欄に敵の Id ごとに入れる。空の欄はキットの仮の部品と形が描く。
4. 文は Keys の欄のキーで引く。ゲームの文の表にそのキーを足し、`BattleScreen.Use(TextLookup)` と `MenuScreen.Use(TextLookup)` で表を渡す。

## 戦闘とメニューの画面の操作

- ↑ ↓ で一覧の項目を指し、Enter で決める。Esc で 1 つ前の一覧に戻る。
- 戦闘: 仲間ごとに指示と相手を選ぶと 1 ラウンドが進む。出来事を見せている間は Enter で先へ送る。指示の一覧で Esc を押すと、前の仲間の指示を選び直す。
- メニュー: ステータス・装備・店の品揃えでは ← → で仲間を替える。装備の候補や店の装備を指すと、付け替えた後のステータスとの差が出る。

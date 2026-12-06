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

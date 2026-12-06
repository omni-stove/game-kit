# 3D Action Kit (`com.omnistove.game-kit.action3d`)

3D アクションのキット。Game Kit (`com.omnistove.game-kit`) の上に乗る。

## 導入

`Packages/manifest.json` の `dependencies` に、core の後に足す。`#` の後ろはタグか SHA にする。

```json
"com.omnistove.game-kit": "https://github.com/omni-stove/game-kit.git?path=/Assets/kits/core#v0.2.0",
"com.omnistove.game-kit.action3d": "https://github.com/omni-stove/game-kit.git?path=/Assets/kits/action3d#v0.1.0"
```

## 遊ぶ

1. 空のシーンに GameObject を 1 つ置き、`Action3D.Runtime.Bootstrap` を付けて Play する。
2. ハブに出た自機を、移動 (WASD・左スティック)・カメラ (マウス・矢印キー・右スティック)・ジャンプ (Space・South)・踏みつけ (左 Shift・左クリック・West) で動かし、開いた扉からステージに入って星を集める。
3. 勝ち負けが決まったら Enter (Start) でもう一度遊ぶ。

## 差し替える

1. `Resources/Action3D/` の JSON を書き換える。カメラの回り方と寄せ方は `camera.json` に書く。
2. キットの JSON を書き換えずにゲームの JSON を使うときは、ブートストラップの欄に入れる。空の欄はキットのファイルを読む。
3. 見た目と音は、ブートストラップの Look と Sounds の欄に入れる。箱と敵は、ステージと敵の `visualId` ごとにも入れられる。

## 確かめる

- `dotnet test dotnet/Action3D.Core.Tests`
- Unity の Test Runner の EditMode で `Action3D.Core.Tests`・`Action3D.Tests`

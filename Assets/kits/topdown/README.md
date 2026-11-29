# Top-Down Action Kit (`com.omnistove.game-kit.topdown`)

見下ろし型アクションのキット。Game Kit (`com.omnistove.game-kit`) の上に乗る。

## 導入

`Packages/manifest.json` の `dependencies` に、core の後に足す。`#` の後ろはタグか SHA にする。

```json
"com.omnistove.game-kit": "https://github.com/omni-stove/game-kit.git?path=/Assets/kits/core#v0.2.0",
"com.omnistove.game-kit.topdown": "https://github.com/omni-stove/game-kit.git?path=/Assets/kits/topdown#v0.1.0"
```

## 遊ぶ

1. `Tools > Game Kit > Top Down > Build Scene` でシーンを組む。
   コマンドラインからは `-batchmode -quit -executeMethod TopDown.Editor.TopDownSceneBuilder.Build` で組み、保存先を `-topDownScenePath Assets/....unity` で替えられる。
2. Play して、移動 (WASD・左スティック)・回避 (Space・South)・振り (J・左クリック・West) で部屋の敵を倒して進む。
3. 勝ち負けが決まったら Enter (Start) でもう一度遊ぶ。

## 差し替える

1. `Resources/TopDown/` の JSON を書き換える。
2. 見た目と音は、ブートストラップの欄に入れる。
3. 部屋や敵の数を変えたら、シーンを組み直す。

キットの JSON を書き換えずにゲームの JSON を使うときは、Demo サンプルを手本にする。

1. Package Manager で Top-Down Action Kit の Samples から Demo を Import する。
2. `Tools > Game Kit > Top Down Demo > Build Scene` でシーンを組み、Play する。キットより部屋が 1 つ多く、敵とプレイヤーの速さが違う。
   コマンドラインからは `-batchmode -quit -executeMethod TopDown.Samples.Demo.Editor.TopDownDemoSceneBuilder.Build` で組み、保存先を `-topDownDemoScenePath Assets/....unity` で替えられる。
3. 取り込んだ Demo の `Resources/TopDownDemo/` を、ゲームの名前の Resources フォルダに写して書き換える。
4. `TopDownDemoSceneBuilder` を写し、`ResourcesFolder` をそのフォルダの名前に、`MenuPath` と `ScenePathArgument` をゲームのものに替えて、シーンを組み直す。

## 確かめる

- `dotnet test dotnet/TopDown.Core.Tests`
- Unity の Test Runner の EditMode で `TopDown.Core.Tests`・`TopDown.Tests`

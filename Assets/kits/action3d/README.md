# 3D Action Kit (`com.omnistove.game-kit.action3d`)

3D アクションのキット。Game Kit (`com.omnistove.game-kit`) の上に乗る。

## 導入

`Packages/manifest.json` の `dependencies` に、core の後に足す。`#` の後ろはタグか SHA にする。

```json
"com.omnistove.game-kit": "https://github.com/omni-stove/game-kit.git?path=/Assets/kits/core#v0.2.0",
"com.omnistove.game-kit.action3d": "https://github.com/omni-stove/game-kit.git?path=/Assets/kits/action3d#v0.1.0"
```

## 遊ぶ

1. `Tools > Game Kit > Action 3D > Build Scene` でシーンを組む。
   コマンドラインからは `-batchmode -quit -executeMethod Action3D.Editor.SceneBuilder.Build` で組み、保存先を `-action3dScenePath Assets/....unity` で替えられる。
   自分のシーンで遊ぶときは、空の GameObject に `Bootstrap` (`Action3D.Runtime`) を付ける。カメラが無ければ作る。
2. Play する。ハブに出た自機を、移動 (WASD・左スティック)・カメラ (マウス・矢印キー・右スティック)・ジャンプ (Space・South)・踏みつけ (左 Shift・左クリック・West) で動かす。
3. 開いた扉 (黄色) に入るとステージに移る。星を取るとハブに戻り、取った星の数で次の扉が開く。
4. 星をすべて集めれば勝ち、残機が尽きれば負け。勝ち負けが決まったら Enter (Start) でもう一度遊ぶ。出来事は Console に `[Action3D]` の行で出る。

## 差し替える

1. `Resources/Action3D/stages.json` を書き換えて、ハブとステージの足場・扉・星・コイン・敵の置き場所を変える。
2. `Resources/Action3D/enemies.json` で敵の種類を、`Resources/Action3D/tuning.json` で自機の走り・跳び・体力・残機を変える。書かなかった項目はキットの既定値になる。
3. `Resources/Action3D/camera.json` でカメラの回り方と、壁に当たったときの寄せ方を変える。
4. `Resources/Action3D/input.json` の割り当てを書き換えて、キーとボタンを変える。
5. キットの JSON を書き換えずにゲームの JSON を使うときは、組んだシーンの `Action3D` にある `Bootstrap` の欄に入れる。空の欄はキットのファイルを読む。
6. 見た目と音は、`Bootstrap` の `Look` と `Sounds` の欄に入れる。空の欄は仮の形のままで、音は鳴らない。箱と敵は、ステージと敵の `visualId` ごとにも入れられる。
7. ハブの始めの位置やカメラを変えたら、シーンを組み直してカメラの始めの位置を合わせる。

ゲームの JSON をシーンビルダーで組み込むときは、Demo サンプルを手本にする。

1. Package Manager で 3D Action Kit の Samples から Demo を Import する。
2. `Tools > Game Kit > Action 3D Demo > Build Scene` でシーンを組み、Play する。キットとはハブとステージが違い、自機は速く走って空中で 2 回跳べる。J でも跳び、K でも踏みつけ、R でも遊び直せる。
   コマンドラインからは `-batchmode -quit -executeMethod Action3D.Samples.Demo.Editor.DemoSceneBuilder.Build` で組み、保存先を `-action3dDemoScenePath Assets/....unity` で替えられる。
3. 取り込んだ Demo の `Resources/Action3DDemo/` を、ゲームの名前の Resources フォルダに写して書き換える。
4. `DemoSceneBuilder` を写し、`ResourcesFolder` をそのフォルダの名前に、`MenuPath`・`ScenePathArgument`・`SaveSlot` をゲームのものに替えて、シーンを組み直す。

## 確かめる

- `dotnet test dotnet/Action3D.Core.Tests`
- Unity の Test Runner の EditMode で `Action3D.Core.Tests`・`Action3D.Tests`。Demo を取り込んだら `Action3D.Samples.Demo.Tests` も

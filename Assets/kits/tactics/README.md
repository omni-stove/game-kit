# Turn-Based Tactics Kit (`com.omnistove.game-kit.tactics`)

ターン制タクティクスのキット。Game Kit (`com.omnistove.game-kit`) の上に乗る。

## 導入

`Packages/manifest.json` の `dependencies` に、core の後に足す。`#` の後ろはタグか SHA にする。

```json
"com.omnistove.game-kit": "https://github.com/omni-stove/game-kit.git?path=/Assets/kits/core#v0.2.0",
"com.omnistove.game-kit.tactics": "https://github.com/omni-stove/game-kit.git?path=/Assets/kits/tactics#v0.1.0"
```

## 遊ぶ

1. `Tools > Game Kit > Tactics > Build Scene` でシーンを組む。
   コマンドラインからは `-batchmode -quit -executeMethod Tactics.Editor.TacticsSceneBuilder.Build` で組み、保存先を `-tacticsScenePath Assets/....unity` で替えられる。
2. Play して、カーソルを WASD・矢印キー・十字キー・左スティックで動かす。
3. 自軍のユニットにカーソルを合わせて決定 (Enter・Space・South) で選び、移動先で決定し、攻撃する相手で決定するか、自分のマスで決定して待機する。行動する前なら取り消し (Esc・East) で移動を戻せる。
4. ターンを終えるときは E (North) を押す。敵が 1 体ずつ動いた後、次のターンになる。
5. 敵を全滅させたら勝ち、自軍が全滅するかターンの上限を越えたら負け。決着したら Enter (Start) でもう一度遊ぶ。

## 差し替える

1. `Resources/Tactics/` の JSON を書き換える。
2. 見た目と音は、ブートストラップの欄に入れる。
3. 地図の大きさを変えたら、シーンを組み直す。

### サンプルを手本にする

キットが Packages の下に入っていて `Resources/Tactics/` を書き換えられないときは、Demo サンプルと同じようにゲームの側に JSON を置く。

1. Package Manager でこのキットの Samples から Demo を Import する。
2. `Tools > Game Kit > Tactics > Build Demo Sample Scene` でシーンを組んで Play し、盤とユニットがキットのものと違うことを見る。
   コマンドラインからは `-batchmode -quit -executeMethod Tactics.Samples.Demo.Editor.TacticsDemoSceneBuilder.Build` で組み、保存先を `-tacticsDemoScenePath Assets/....unity` で替えられる。
3. サンプルの `Resources/TacticsDemo/` をゲームの `Resources/` の下の別の名前のフォルダに写して書き換える。`Tactics` という名前にはしない。
4. サンプルの `Scripts/Editor/TacticsDemoSceneBuilder.cs` を写し、`ResourcesFolder` を 3 のフォルダ名に、メニューと保存先をゲームのものに替える。
5. 4 のメニューでシーンを組み直す。

## 確かめる

- `dotnet test dotnet/Tactics.Core.Tests`
- Unity の Test Runner の EditMode で `Tactics.Core.Tests`・`Tactics.Tests`
- Demo サンプルを Import したら `Tactics.Samples.Demo.Tests`

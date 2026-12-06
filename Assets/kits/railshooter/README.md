# Rail Shooter Kit (`com.omnistove.game-kit.railshooter`)

決まった道筋を進みながら撃つレールシューティングのキット。Game Kit (`com.omnistove.game-kit`) の上に乗る。

## 導入

`Packages/manifest.json` の `dependencies` に、core の後に足す。`#` の後ろはタグか SHA にする。

```json
"com.omnistove.game-kit": "https://github.com/omni-stove/game-kit.git?path=/Assets/kits/core#v0.2.0",
"com.omnistove.game-kit.railshooter": "https://github.com/omni-stove/game-kit.git?path=/Assets/kits/railshooter#v0.1.0"
```

## 遊ぶ

1. `Tools > Game Kit > Rail Shooter > Build Scene` でシーンを組む。
   コマンドラインからは `-batchmode -quit -executeMethod RailShooter.Editor.SceneBuilder.Build` で組み、保存先を `-railShooterScenePath Assets/....unity` で替えられる。
   自分のシーンで遊ぶときは、空の GameObject に `Bootstrap` (`RailShooter.Runtime`) を付ける。カメラが無ければ作る。
2. Play する。自機は道筋を自動で進む。移動 (WASD・左スティック)・照準 (矢印キー・マウス・右スティック)・ショット (J・左クリック・South) で撃つ。
3. ショットを押し続けると照準の線に重なる敵に印がつき、離すと印の敵へ追尾弾が飛ぶ。
4. 横転 (Space・右クリック・East) で敵の弾をはじく。加速 (左 Shift・右トリガー)・減速 (左 Ctrl・左トリガー) でゲージを使う。
5. 道筋の終わりでボスが出る。ボスの部位をすべて壊せば勝ち、体力が尽きれば負け。勝ち負けが決まったら Enter (Start) でもう一度遊ぶ。出来事は Console に `[RailShooter]` の行で出る。

## 差し替える

1. `Resources/RailShooter/paths.json` の道筋を書き換える。道筋は `id` で引かれるので、`id` は残して `points` の点 (x, y, z) と、点から次の点までの区間ごとの `speeds` を変える。`speeds` は点の数より 1 つ少なく並べる。
2. `Resources/RailShooter/enemies.json` の敵とボスを書き換える。`enemies` には敵ごとに `id` と動き方の `motion` (`Formation`・`Cross`・`Turret`) と体力の `health` を、撃つ敵には `gun` を書く。`bosses` にはボスごとに `parts` へ部位を並べ、部位ごとに `health` を書く。
3. `Resources/RailShooter/stages.json` の出現表を書き換える。`spawns` の行ごとに、自機が道のりの `at` まで進んだときに出す敵の `enemyId` を書く。`rings` には体力が戻る輪を立てる道のりの `at` を、`bossId` には道筋の終わりで戦うボスの `id` を書く。
4. `Resources/RailShooter/tuning.json` の値を書き換えて、自機と弾の手応えを変える。書かなかった項目はキットの既定値になる。
5. `Resources/RailShooter/view.json` の値を書き換えて、進める刻み・カメラの離れ方と傾き・道しるべの間隔を変える。
6. `Resources/RailShooter/input.json` の割り当てを書き換えて、キーとボタンを変える。
7. 見た目と音は、組んだシーンの `RailShooter` にある `Bootstrap` の `Look` と `Sounds` の欄に入れる。空の欄は仮の形のままで、音は鳴らない。敵とボスの部位は `visualId` ごとに入れられる。
8. キットの JSON を書き換えずにゲームの JSON を使うときは、`Bootstrap` の欄に入れる。遊ぶステージは欄のステージの `id` で選ぶ。
9. 道筋やステージを変えたら、シーンを組み直してカメラの始めの位置を合わせる。

キットの JSON を書き換えずにゲームの JSON を使うときは、Demo サンプルを手本にする。

1. Package Manager で Rail Shooter Kit の Samples から Demo を Import する。
2. `Tools > Game Kit > Rail Shooter Demo > Build Scene` でシーンを組み、Play する。キットより道筋が長く曲がりくねり、敵とボスが違う。K でも撃て、L でも横転でき、E と Q でも加速と減速ができる。
   コマンドラインからは `-batchmode -quit -executeMethod RailShooter.Samples.Demo.Editor.DemoSceneBuilder.Build` で組み、保存先を `-railShooterDemoScenePath Assets/....unity` で替えられる。
3. 取り込んだ Demo の `Resources/RailShooterDemo/` を、ゲームの名前の Resources フォルダに写して書き換える。遊ぶのは `stages.json` の先頭のステージになる。
4. `DemoSceneBuilder` を写し、`ResourcesFolder` をそのフォルダの名前に、`MenuPath` と `ScenePathArgument` をゲームのものに替えて、シーンを組み直す。

## 確かめる

- `dotnet test dotnet/RailShooter.Core.Tests`
- Unity の Test Runner の EditMode で `RailShooter.Core.Tests`・`RailShooter.Tests`

# Brawler Kit (`com.omnistove.game-kit.brawler`)

ベルトスクロールの殴り合いアクションのキット。Game Kit (`com.omnistove.game-kit`) の上に乗る。

## 導入

`Packages/manifest.json` の `dependencies` に、core の後に足す。`#` の後ろはタグか SHA にする。

```json
"com.omnistove.game-kit": "https://github.com/omni-stove/game-kit.git?path=/Assets/kits/core#v0.2.0",
"com.omnistove.game-kit.brawler": "https://github.com/omni-stove/game-kit.git?path=/Assets/kits/brawler#v0.1.0"
```

## 遊ぶ

1. `Tools > Game Kit > Brawler > Build Scene` でシーンを組む。
   コマンドラインからは `-batchmode -quit -executeMethod Brawler.Editor.SceneBuilder.Build` で組み、保存先を `-brawlerScenePath Assets/....unity` で替えられる。
2. Play すると、少し上の手前から見た道に自機 (青いカプセル) が出る。白い印が向いている方が前。最初の区画で敵 (赤いカプセル) が出て、画面がその区画で止まる。
3. WASD か矢印キー (ゲームパッドの左スティックか十字キー) で左右と奥・手前へ歩く。左 Shift (右肩ボタン) を押しながら左右へ動くと走る。
4. J (西ボタン) で殴る。当たっている間に続けて押すと 3 段目まで続き、3 段目で敵が倒れる。K か Space (南ボタン) で跳び、空中で J を押すと蹴る。走りながら J を押すと体当たりになる。
5. 敵の近くで U (東ボタン) を押すとつかんで投げる。L (北ボタン) で体力を少し払い、周りの敵をまとめて吹き飛ばす。
6. 箱を殴ると壊れ、食べ物 (体力が戻る) か硬貨 (点が入る) が出る。上を歩くと拾う。
7. 区画の敵を全部倒すと画面が右へ流れるようになる。最後の区画のボス (紫のカプセル) を倒せば勝ち、残機が尽きれば負け。決まったら Enter (Start) を押すと始めから遊ぶ。
8. Console に `[Brawler]` で始まる行が出る。

## 差し替える

1. `Resources/Brawler/stages.json` で区画・敵の波・壊せる物・拾う物・残機を、`enemies.json` で敵を、`moves.json` で技を、`tuning.json` で歩く速さ・跳ぶ高さ・道の奥行きなどを書き換える。
2. `Resources/Brawler/view.json` でカメラの高さ (`cameraHeight`)・離れ方 (`cameraDistance`)・視野角 (`fieldOfView`)・追う速さ (`followSharpness`) と、当てたときに送る画面効果の Id (`hitPulse`・`specialPulse`) を変える。
3. `Resources/Brawler/input.json` でキーやボタンを付け替える。操作の名前 (`Move`・`Attack`・`Jump`・`Special`・`Grab`・`Run`・`Restart`) は残す。
4. キットのファイルを書き換えずに別のゲームにするときは、同じ形の JSON をゲームのフォルダに置き、組んだシーンの `Brawler` に付いた `Bootstrap` の同じ名前の欄に入れる。遊ぶステージは `Stage Id` の欄に `stages.json` の `id` を書く。
5. 見た目は `Bootstrap` の `Look` の欄にプレハブを入れる。自機は `Player`、敵は `Enemy`、壊せる物は `Prop`、拾う物は `Item`、地面は `Ground`、奥の壁は `Backdrop`、体力の棒は `Health Bar` に入れる。
6. 敵の種類ごと・拾う物ごとの見た目は、`Look` の `Enemies`・`Items` に JSON の `id` (`grunt`・`boss`・`food` など) とプレハブを組にして足す。
7. 自機・敵・壊せる物・拾う物のプレハブは、足元を原点に、右 (+X) を向けて作る。3D のモデルでも、裏も描く材質で板に貼った絵でもよい。地面・奥の壁・体力の棒は中心を原点に 1 x 1 x 1 で作る。
8. 音は `Bootstrap` の `Sounds` の欄にクリップを入れる。空の欄は鳴らない。

キットの JSON を書き換えずにゲームの JSON を使うときは、Demo サンプルを手本にする。

1. Package Manager で Brawler Kit の Samples から Demo を Import する。
2. `Tools > Game Kit > Brawler Demo > Build Scene` でシーンを組み、Play する。弱攻撃が 4 段まで続き、港の 4 つの区画で別の敵と戦い、最後に親方 (紫のカプセル) を倒せば勝つ。Z・X・C・V・R でも殴る・跳ぶ・つかむ・必殺技・やり直しができる。
   コマンドラインからは `-batchmode -quit -executeMethod Brawler.Samples.Demo.Editor.DemoSceneBuilder.Build` で組み、保存先を `-brawlerDemoScenePath Assets/....unity` で替えられる。
3. 取り込んだ Demo の `Resources/BrawlerDemo/` を、ゲームの名前の Resources フォルダに写して書き換える。
4. `DemoSceneBuilder` を写し、`ResourcesFolder` をそのフォルダの名前に、`MenuPath` と `ScenePathArgument` をゲームのものに替えて、シーンを組み直す。

## 確かめる

- `dotnet test dotnet/Brawler.Core.Tests`
- Unity の Test Runner の EditMode で `Brawler.Core.Tests` と `Brawler.Tests`。Demo を取り込んでいれば `Brawler.Samples.Demo.Tests` も

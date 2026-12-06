# Shmup Kit (`com.omnistove.game-kit.shmup`)

シューティング (shoot 'em up) のキット。Game Kit (`com.omnistove.game-kit`) の上に乗る。

## 導入

`Packages/manifest.json` の `dependencies` に、core の後に足す。`#` の後ろはタグか SHA にする。

```json
"com.omnistove.game-kit": "https://github.com/omni-stove/game-kit.git?path=/Assets/kits/core#v0.2.0",
"com.omnistove.game-kit.shmup": "https://github.com/omni-stove/game-kit.git?path=/Assets/kits/shmup#v0.1.0"
```

## 遊ぶ

1. `Tools > Game Kit > Shmup > Build Scene` でシーンを組む。
   コマンドラインからは `-batchmode -quit -executeMethod Shmup.Editor.SceneBuilder.Build` で組み、保存先を `-shmupScenePath Assets/....unity` で替えられる。
2. Play すると、縦長の画面の下に自機 (三角) が出て、上から敵 (円) が弾を撃ってくる。
3. 矢印キーか WASD (ゲームパッドの左スティックか十字キー) で動き、Z (南ボタン) を押している間ショットを撃つ。
4. 左 Shift (右肩ボタン) を押している間は遅くなり、当たり判定の白い円が出る。
5. 弾に囲まれたら X (東ボタン) でボムを使う。画面の敵弾が消え、少しの間弾に当たらない。
6. 最後に出るボスを倒せば勝ち、残機が尽きれば負け。決まったら R (Start) でもう一度遊ぶ。

## 差し替える

1. `Resources/Shmup/patterns.json` の弾幕を書き換える。弾幕は `id` で引かれるので、`id` は残して弾数や角度を変える。
2. `Resources/Shmup/enemies.json` の敵を書き換える。撃つ弾幕は `patternId` に弾幕の `id` を書く。ボスは `phases` に段ごとの体力・弾幕・制限時間を並べる。
3. `Resources/Shmup/stage.json` の `spawns` に敵を出す時刻と道筋の点を、`boss` に最後に出す敵を書く。敵は `enemyId` に敵の `id` を書く。
4. `Resources/Shmup/tuning.json` で自機の速さ・残機・ボム・ショットの形を変える。
5. `Resources/Shmup/input.json` でキーやボタンを付け替える。操作の名前 (`Move`・`Focus`・`Shot`・`Bomb`・`Restart`) は残す。
6. キットのファイルを書き換えずに別のゲームにするときは、同じ形の JSON をゲームのフォルダに置き、組んだシーンの `Shmup` に付いた `Bootstrap` の同じ名前の欄に入れる。
7. 見た目は `Bootstrap` の `Look` の `Entries` に、JSON の `visualId` (`player.ship`・`enemy.drone`・`bullet.round` など) とプレハブを組にして足す。プレハブは中心を原点に直径 1 で、前を +Y にして作る。弾はプレハブのメッシュと材質だけを使う。
8. 音は `Bootstrap` の `Sounds` の欄にクリップを入れる。空の欄は鳴らない。

キットの JSON を書き換えずにゲームの JSON を使うときは、Demo サンプルを手本にする。

1. Package Manager で Shmup Kit の Samples から Demo を Import する。
2. `Tools > Game Kit > Shmup Demo > Build Scene` でシーンを組み、Play する。キットより画面が細長く、敵と弾幕とボスが違う。Space でも撃て、B でもボムを使える。
   コマンドラインからは `-batchmode -quit -executeMethod Shmup.Samples.Demo.Editor.DemoSceneBuilder.Build` で組み、保存先を `-shmupDemoScenePath Assets/....unity` で替えられる。
3. 取り込んだ Demo の `Resources/ShmupDemo/` を、ゲームの名前の Resources フォルダに写して書き換える。
4. `DemoSceneBuilder` を写し、`ResourcesFolder` をそのフォルダの名前に、`MenuPath` と `ScenePathArgument` をゲームのものに替えて、シーンを組み直す。

## 確かめる

- `dotnet test dotnet/Shmup.Core.Tests`
- Unity の Test Runner の EditMode で `Shmup.Core.Tests` と `Shmup.Tests`

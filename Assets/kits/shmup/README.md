# Shmup Kit (`com.omnistove.game-kit.shmup`)

シューティング (shoot 'em up) のキット。Game Kit (`com.omnistove.game-kit`) の上に乗る。

## 導入

`Packages/manifest.json` の `dependencies` に、core の後に足す。`#` の後ろはタグか SHA にする。

```json
"com.omnistove.game-kit": "https://github.com/omni-stove/game-kit.git?path=/Assets/kits/core#v0.2.0",
"com.omnistove.game-kit.shmup": "https://github.com/omni-stove/game-kit.git?path=/Assets/kits/shmup#v0.1.0"
```

## 動かす

1. シーンに空の GameObject を置き、`Bootstrap` を付ける。
2. Play する。

## 遊ぶ

縦長の画面の下に自機 (三角) が出て、上から敵 (円) が弾を撃ってくる。最後に出るボスを倒せば勝ち、残機が尽きれば負け。

- 移動: 矢印キーか WASD、ゲームパッドの左スティックか十字キー
- ショット: Z、ゲームパッドの南ボタン
- 低速 (押している間だけ遅くなり、当たり判定の白い円が出る): 左 Shift、ゲームパッドの右肩ボタン
- ボム (画面の敵弾を消し、少しの間弾に当たらない): X、ゲームパッドの東ボタン
- やり直し (勝ち負けが決まった後): R、ゲームパッドの Start

## 差し替える

1. `Resources/Shmup/patterns.json` の弾幕を書き換える。弾幕は `id` で引かれるので、`id` は残して弾数や角度を変える。
2. `Resources/Shmup/enemies.json` の敵を書き換える。撃つ弾幕は `patternId` に弾幕の `id` を書く。ボスは `phases` に段ごとの体力・弾幕・制限時間を並べる。
3. `Resources/Shmup/stage.json` の `spawns` に敵を出す時刻と道筋の点を、`boss` に最後に出す敵を書く。敵は `enemyId` に敵の `id` を書く。
4. `Resources/Shmup/tuning.json` で自機の速さ・残機・ボム・ショットの形を変える。
5. `Resources/Shmup/input.json` でキーやボタンを付け替える。操作の名前 (`Move`・`Focus`・`Shot`・`Bomb`・`Restart`) は残す。
6. キットのファイルを書き換えずに別のゲームにするときは、同じ形の JSON をゲームのフォルダに置き、`Bootstrap` の同じ名前の欄に入れる。
7. 見た目は `Bootstrap` の `Look` の `Entries` に、JSON の `visualId` (`player.ship`・`enemy.drone`・`bullet.round` など) とプレハブを組にして足す。プレハブは中心を原点に直径 1 で、前を +Y にして作る。弾はプレハブのメッシュと材質だけを使う。
8. 音は `Bootstrap` の `Sounds` の欄にクリップを入れる。空の欄は鳴らない。

## 確かめる

- `dotnet test dotnet/Shmup.Core.Tests`
- Unity の Test Runner の EditMode で `Shmup.Core.Tests` と `Shmup.Tests`

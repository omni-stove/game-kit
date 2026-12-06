# Shmup Kit (`com.omnistove.game-kit.shmup`)

シューティング (shoot 'em up) のキット。Game Kit (`com.omnistove.game-kit`) の上に乗る。

## 導入

`Packages/manifest.json` の `dependencies` に、core の後に足す。`#` の後ろはタグか SHA にする。

```json
"com.omnistove.game-kit": "https://github.com/omni-stove/game-kit.git?path=/Assets/kits/core#v0.2.0",
"com.omnistove.game-kit.shmup": "https://github.com/omni-stove/game-kit.git?path=/Assets/kits/shmup#v0.1.0"
```

## 差し替える

1. `Resources/Shmup/patterns.json` の弾幕を書き換える。弾幕は `id` で引かれるので、`id` は残して弾数や角度を変える。
2. `Resources/Shmup/enemies.json` の敵を書き換える。撃つ弾幕は `patternId` に弾幕の `id` を書く。ボスは `phases` に段ごとの体力・弾幕・制限時間を並べる。
3. `Resources/Shmup/stage.json` の `spawns` に敵を出す時刻と道筋の点を、`boss` に最後に出す敵を書く。敵は `enemyId` に敵の `id` を書く。
4. `Resources/Shmup/tuning.json` で自機の速さ・残機・ボム・ショットの形を変える。
5. `Resources/Shmup/input.json` でキーやボタンを付け替える。操作の名前 (`Move`・`Focus`・`Shot`・`Bomb`) は残す。

## 確かめる

- `dotnet test dotnet/Shmup.Core.Tests`
- Unity の Test Runner の EditMode で `Shmup.Core.Tests`

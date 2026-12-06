# Rail Shooter Kit (`com.omnistove.game-kit.railshooter`)

決まった道筋を進みながら撃つレールシューティングのキット。Game Kit (`com.omnistove.game-kit`) の上に乗る。

## 導入

`Packages/manifest.json` の `dependencies` に、core の後に足す。`#` の後ろはタグか SHA にする。

```json
"com.omnistove.game-kit": "https://github.com/omni-stove/game-kit.git?path=/Assets/kits/core#v0.2.0",
"com.omnistove.game-kit.railshooter": "https://github.com/omni-stove/game-kit.git?path=/Assets/kits/railshooter#v0.1.0"
```

## 差し替える

1. `Resources/RailShooter/paths.json` の道筋を書き換える。道筋は `id` で引かれるので、`id` は残して `points` の点 (x, y, z) と、点から次の点までの区間ごとの `speeds` を変える。`speeds` は点の数より 1 つ少なく並べる。
2. `Resources/RailShooter/enemies.json` の敵とボスを書き換える。`enemies` には敵ごとに `id` と動き方の `motion` (`Formation`・`Cross`・`Turret`) と体力の `health` を、撃つ敵には `gun` を書く。`bosses` にはボスごとに `parts` へ部位を並べ、部位ごとに `health` を書く。
3. `Resources/RailShooter/stages.json` の出現表を書き換える。`spawns` の行ごとに、自機が道のりの `at` まで進んだときに出す敵の `enemyId` を書く。`rings` には体力が戻る輪を立てる道のりの `at` を、`bossId` には道筋の終わりで戦うボスの `id` を書く。
4. `Resources/RailShooter/tuning.json` の値を書き換えて、自機と弾の手応えを変える。書かなかった項目はキットの既定値になる。

## 確かめる

- `dotnet test dotnet/RailShooter.Core.Tests`
- Unity の Test Runner の EditMode で `RailShooter.Core.Tests`

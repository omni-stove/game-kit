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
2. `Resources/RailShooter/tuning.json` の値を書き換えて、自機と弾の手応えを変える。書かなかった項目はキットの既定値になる。

## 確かめる

- `dotnet test dotnet/RailShooter.Core.Tests`
- Unity の Test Runner の EditMode で `RailShooter.Core.Tests`

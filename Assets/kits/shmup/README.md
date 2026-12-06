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

## 確かめる

- `dotnet test dotnet/Shmup.Core.Tests`
- Unity の Test Runner の EditMode で `Shmup.Core.Tests`

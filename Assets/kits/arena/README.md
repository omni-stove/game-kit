# Arena Robot Battle Kit (`com.omnistove.game-kit.arena`)

パーツを組んだ小さなロボットが閉じた場で撃ち合うキット。Game Kit (`com.omnistove.game-kit`) の上に乗る。

## 導入

`Packages/manifest.json` の `dependencies` に、core の後に足す。`#` の後ろはタグか SHA にする。

```json
"com.omnistove.game-kit": "https://github.com/omni-stove/game-kit.git?path=/Assets/kits/core#v0.2.0",
"com.omnistove.game-kit.arena": "https://github.com/omni-stove/game-kit.git?path=/Assets/kits/arena#v0.1.0"
```

## 差し替える

1. `Resources/Arena/` の JSON を書き換える。
2. 機体の能力は `RobotStatsComposer.Compose(loadout, parts, spec.BaseStats)` に機体の `Loadout`・パーツの一覧・`tuning.json` の `baseStats` を渡して作る。
3. 撃つスロットごとに `new ShotEmitter(stats.ShotOf(slot), robotId)` を持ち、毎フレーム `Tick` に引き金・銃口・狙う向きを渡す。出た `Projectile` は毎フレーム `Advance(dt, 相手の RobotCapsule)` で動かし、`TryHit` が返す `ShotHit` の `Damage` を体力に、`DownPower` をダウン値に当てる。撃ち方を足すときは `parts.json` の `shot` に `kind` (`straight` / `homing` / `arc` / `placed` / `pod`) と値を書く。

## 確かめる

- `dotnet test dotnet/Arena.Core.Tests`
- Unity の Test Runner の EditMode で `Arena.Core.Tests`・`Arena.Tests`

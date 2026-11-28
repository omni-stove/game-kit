# Game Kit (`com.omnistove.game-kit`)

ジャンルによらず、どのゲームでも使う土台だけを持つ UPM パッケージ。
ジャンルごとのゲームの進行は `com.omnistove.game-kit.<ジャンル>` (`Assets/kits/<ジャンル>`。今はシューターの `shooter`) が持ち、このパッケージに依存する。

## 入っているもの

型は README に並べず、アセンブリのソースを正本とする。

| アセンブリ | ソース |
| --- | --- |
| `GameKit.Core` | `Scripts/Core` (下の `World`・`Navigation` を除く) |
| `GameKit.World` | `Scripts/Core/World` |
| `GameKit.Navigation` | `Scripts/Core/Navigation` |
| `GameKit.Net` | `Scripts/Net` |
| `GameKit.Runtime` | `Scripts/Runtime` |

`GameKit.Runtime` のほかは Unity に依存しない (`noEngineReferences`)。専用サーバーは `dotnet/GameKit.Core`・`dotnet/GameKit.Net` で同じソースをビルドする。`GameKit.Net` の UDP は LiteNetLib を使うので、`Assets/Plugins/LiteNetLib` を入れる。

## 決まり

- ゲームのアセンブリ (`Shooter.*` など) を参照しない。`InternalsVisibleTo` でゲームのアセンブリに中身を見せない。ゲームが使うものは公開の API にする。
- 決まりは `Tests/EditMode/Core/GameKitBoundaryTests.cs`・`Tests/EditMode/Core/GenreNeutralTypesTests.cs`・`Tests/EditMode/Core/KitLayoutTests.cs`・`Tests/EditMode/Runtime/GameKitRuntimeBoundaryTests.cs` が確かめる。確かめる型は分野ごとの `partial` のファイル (`GameKitBoundaryTests.<分野>.cs` など) に置く。

## 導入

`Packages/manifest.json` の `dependencies` に、ゲームのキットより先に足す。`#` の後ろはタグか SHA にする。

```json
"com.omnistove.game-kit": "https://github.com/omni-stove/game-kit.git?path=/Assets/kits/core#v0.2.0"
```

`GameKit.Runtime` が Input System を使うので、`com.unity.inputsystem` を依存に持つ。

## サンプル `Minimal`

ジャンルのキットを入れずに core だけで動く最小のゲーム。Package Manager の Game Kit の Samples から取り込む (このリポジトリでは `Assets/Samples/GameKitMinimal/` で、中身は `Assets/kits/core/Samples~/Minimal`)。

1. `Tools > Game Kit > Minimal Sample > Build Scene` で、空のシーンに床・プレイヤーのカプセル・的を組み、サンプルの `Scenes/Minimal.unity` に保存する。コマンドラインからは `-batchmode -quit -executeMethod GameKit.Samples.Minimal.Editor.MinimalSceneBuilder.Build` で組み、保存先を `-minimalScenePath Assets/....unity` で替えられる。
2. Play して、移動 (WASD・左スティック)・ジャンプ (Space)・攻撃 (J) で的を壊す。決めた数を壊すと勝ち、時間切れか落ちすぎると負け。Enter でもう一度遊ぶ。
3. L で言語 (ja・en) を切り替え、R で攻撃のキーを選び直し、Backspace で割り当てを戻す。言語と割り当ては PlayerPrefs (`GameKit.Minimal.Language`・`GameKit.Minimal.InputBindingOverrides`) に、遊んだ記録は `persistentDataPath/GameKitMinimal` に保存し、次に起動したときに読む。

調整値・入力の割り当て・文は、サンプルの `Resources/GameKitMinimal/` の JSON (`tuning.json`・`input.json`・`Localization/<言語>/`) にある。的の数を変えたらシーンを組み直す (組み直さなくても、Play の間だけ見た目を作り直して遊べる)。見た目はブートストラップの欄に床・プレイヤー・的のプレハブと材質を入れると差し替わり、空ならコードで仮の形を作る。差し替えのプレハブは足元を原点にする。

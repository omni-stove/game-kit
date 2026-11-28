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
"com.omnistove.game-kit": "https://github.com/omni-stove/game-kit.git?path=/Assets/kits/core#v0.1.0"
```

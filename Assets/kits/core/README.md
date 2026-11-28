# Game Kit (`com.omnistove.game-kit`)

ジャンルによらず、どのゲームでも使う土台だけを持つ UPM パッケージ。
ジャンルごとのゲームの進行は `com.omnistove.game-kit.<ジャンル>` (`Assets/kits/<ジャンル>`。今はシューターの `shooter`) が持ち、このパッケージに依存する。

## 入っているもの

型は分野ごとのファイルに並べる。分野の一覧と、分野のファイルを足す手順は [Docs~/README.md](Docs~/README.md) にある。

| アセンブリ | 名前空間 | 分野 |
| --- | --- | --- |
| `GameKit.Core` | `GameKit.Core` | [Json](Docs~/Json.md)・[Tuning](Docs~/Tuning.md)・[Time](Docs~/Time.md)・[Input](Docs~/Input.md)・[Save](Docs~/Save.md)・[Services](Docs~/Services.md)・[Replay](Docs~/Replay.md)・[Playlist](Docs~/Playlist.md)・[Chat](Docs~/Chat.md)・[Match](Docs~/Match.md)・[Online](Docs~/Online.md)・[Items](Docs~/Items.md)・[Markers](Docs~/Markers.md)・[Hud](Docs~/Hud.md)・[Client](Docs~/Client.md)・[Character](Docs~/Character.md)・[Party](Docs~/Party.md)・[Progression](Docs~/Progression.md)・[Spectate](Docs~/Spectate.md)・[Telemetry](Docs~/Telemetry.md)・[Economy](Docs~/Economy.md)・[Pickups](Docs~/Pickups.md)・[Quest](Docs~/Quest.md)・[Dialogue](Docs~/Dialogue.md) |
| `GameKit.World` | `GameKit.World` | [World](Docs~/World.md) |
| `GameKit.Navigation` | `GameKit.Navigation` | [Navigation](Docs~/Navigation.md) |
| `GameKit.Net` | `GameKit.Net` | [Net](Docs~/Net.md) |
| `GameKit.Runtime` | `GameKit.Runtime` | Unity の Input System の上の [Input](Docs~/Input.md#gamekitruntime)・手元のファイルとクラウドセーブの [Save](Docs~/Save.md#gamekitruntime) |

`GameKit.Runtime` のほかは Unity に依存しない (`noEngineReferences`)。専用サーバーは `dotnet/GameKit.Core`・`dotnet/GameKit.Net` で同じソースをビルドする。`GameKit.Net` の UDP は LiteNetLib を使うので、`Assets/Plugins/LiteNetLib` を入れる。

## 決まり

- ゲームのアセンブリ (`Shooter.*` など) を参照しない。`InternalsVisibleTo` でゲームのアセンブリに中身を見せない。ゲームが使うものは公開の API にする。
- 決まりは `Tests/EditMode/Core/GameKitBoundaryTests.cs`・`Tests/EditMode/Core/GenreNeutralTypesTests.cs`・`Tests/EditMode/Core/KitLayoutTests.cs`・`Tests/EditMode/Runtime/GameKitRuntimeBoundaryTests.cs` が確かめる。確かめる型は分野ごとの `partial` のファイル (`GameKitBoundaryTests.<分野>.cs` など) に置く。

## 導入

`Packages/manifest.json` の `dependencies` に、ゲームのキットより先に足す。`#` の後ろはタグか SHA にする。

```json
"com.omnistove.game-kit": "https://github.com/omni-stove/game-kit.git?path=/Assets/kits/core#v0.1.0"
```

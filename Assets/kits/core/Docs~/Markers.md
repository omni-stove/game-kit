# Markers

ピン・ミニマップ・ネームプレート。

- アセンブリと名前空間: `GameKit.Core`
- ソース: `Scripts/Core/Markers`
- 境界のテスト: `Tests/EditMode/Core/GenreNeutralTypesTests.Markers.cs` (`PingAim`・`MinimapContact` のジャンルのキットが使う静的メソッドは `GenreNeutralTypesTests.cs` の `MarkerHelperIsPublicForGenreKits`)

| まとまり | 型 |
| --- | --- |
| ピン | `Ping`・`PingAim`・`PingCandidate`・`PingHit`・`PingKind`・`PingSpec`・`PingRefusal`・`PingRemoval`・`PingTrackResult` |
| ピンの画面の位置 | `PingScreen`・`PingScreenEdge`・`PingScreenPlacement` |
| ミニマップ | `MinimapProjection`・`MinimapContact`・`MinimapContactKind`・`MinimapSpec`・`MinimapJson`・`MinimapLog`・`MinimapStatus` |
| ネームプレート | `NameplateRule`・`NameplateContact`・`NameplateSpec`・`NameplateJson`・`NameplateLog` |

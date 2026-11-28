# Services

アカウントとクラウドセーブの値と判定、コスメのカタログ、リーダーボードの値。

- アセンブリと名前空間: `GameKit.Core`
- ソース: `Scripts/Core/Services`
- 境界のテスト: `Tests/EditMode/Core/GameKitBoundaryTests.Services.cs`

| まとまり | 型 |
| --- | --- |
| アカウント | `AccountStatus`・`AccountLog`・`AccountLoginResult` |
| クラウドセーブ | `CloudSaveMerge`・`CloudSaveEnvelope`・`CloudSaveStamps`・`CloudSaveStamp`・`CloudSaveAction`・`CloudSaveLog` |
| コスメのカタログ | `CosmeticCatalog`・`CosmeticJson`・`CosmeticLog` |
| リーダーボード | `LeaderboardSpec`・`LeaderboardJson`・`LeaderboardStatus`・`PlayerStat` |

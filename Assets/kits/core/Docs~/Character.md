# Character

体力・スタミナ・エモート・掛け声と、触れる物の案内。

- アセンブリと名前空間: `GameKit.Core`
- ソース: `Scripts/Core` の直下
- 境界のテスト: `Tests/EditMode/Core/GenreNeutralTypesTests.Character.cs`

| まとまり | 型 |
| --- | --- |
| 体力 | `Health` |
| 触れる物の案内 | `InteractHint` |
| スタミナ | `StaminaMeter`・`StaminaSpec`・`StaminaJson`・`Stamina`・`StaminaLog`・`StaminaStatus` |
| エモート | `EmoteSpec`・`EmoteJson`・`EmoteLog`・`EmoteRefusal`・`Emote`・`EmoteStopReason` |
| 掛け声の間隔と混み具合の判定 | `BarkPacing`・`BarkSelector`・`BarkVerdict` |

- スタミナを一回ごとに払う動きの種類は、ゲームがキーの文字列で決める。
- 掛け声の種類は、ゲームがキーの文字列で決める。

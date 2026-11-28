# Match

チーム・参加者・出現地点、モードの進行と勝ち負け、出直し、スコアボード、チームの色。

- アセンブリと名前空間: `GameKit.Core`
- ソース: `Scripts/Core/Match`
- 境界のテスト: `Tests/EditMode/Core/GenreNeutralTypesTests.Match.cs`

| まとまり | 型 |
| --- | --- |
| チーム | `Team`・`TeamRelation`・`TeamAssigner`・`TeamBalancer`・`TeamBalanceMember`・`TeamMove`・`ITeamLayout` |
| 参加者と陣営 | `Participant`・`ParticipantTable`・`IParticipants`・`Side`・`SideScore` |
| 出現地点 | `SpawnPoint`・`SpawnSelector` |
| モードの進行 | `IGameMode`・`GameModeState`・`ModeSession`・`ModeOutcome`・`ModeStatus`・`RoundSession`・`RoundPhase`・`RoundEndReason` |
| 勝ち負けと得点 | `Match`・`MatchOutcome`・`MatchResult`・`IWinCondition`・`IScoreRule`・`ScoreLimitWin` |
| 出直し | `IRespawnPolicy`・`RespawnAnchor`・`RespawnAnchorOrder`・`RespawnCountdown` |
| スコアボード | `ScoreboardRows`・`ScoreboardEntry`・`ScoreboardSection`・`ScoreboardName`・`ScoreboardNameKind`・`ScoreboardConnection` |
| チームの色 | `TeamPalette`・`TeamPaletteJson`・`ColorPalette`・`PaletteColor` |

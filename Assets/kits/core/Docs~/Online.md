# Online

オンラインの値: マップの投票、参加と入り直し、ロビー、通報とブロック、文字とボイス、サーバーの運用、予測と巻き戻し、腕前の評価。

- アセンブリと名前空間: `GameKit.Core`
- ソース: `Scripts/Core/Online`
- 境界のテスト: `Tests/EditMode/Core/GenreNeutralTypesTests.Online.cs`

| まとまり | 型 |
| --- | --- |
| マップの投票 | `MapVote`・`MapVoteCandidate`・`MapVoteCast`・`MapVoteDecision`・`MapVoteDecisionReason`・`MapVoteStatus`・`MapVoteLog` |
| 参加と入り直し | `JoinCode`・`JoinCodeOutcome`・`RejoinKey`・`RetrySchedule`・`ConnectionExtras`・`DisconnectKind` |
| ロビー | `LobbyAttribute`・`LobbyCommand` |
| 通報とブロック | `ReportReason`・`BlockList` |
| 文字とボイス | `TextChat`・`VoiceSettings`・`VoiceStatus` |
| サーバーの運用 | `ServerDrainState`・`ServerDrainStop`・`ServerLogFormat` |
| 予測と巻き戻し | `TickClock`・`PredictionBuffer<TInput, TState>`・`ReconcileOutcome`・`ReconcileResult` |
| 腕前の評価 | `SkillRating`・`SkillSpec`・`SkillSave`・`SkillJson`・`SkillLog` |

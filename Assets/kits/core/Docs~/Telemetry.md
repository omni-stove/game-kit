# Telemetry

テレメトリーと運用のイベントログ。

- アセンブリと名前空間: `GameKit.Core`
- ソース: `Scripts/Core/Telemetry`
- 境界のテスト: `Tests/EditMode/Core/GenreNeutralTypesTests.Telemetry.cs`

| まとまり | 型 |
| --- | --- |
| 記録 | `TelemetryRecorder`・`TelemetryMatchSummary`・`TelemetryOrigin`・`TelemetrySpec`・`TelemetryJson`・`TelemetryLog` |
| 送り先 | `ITelemetrySink`・`TelemetrySink`・`TelemetrySinks`・`HttpTelemetrySink`・`JsonLinesTelemetrySink`・`FlatJsonObject` |
| 運用のイベントログ | `ServerEventLog` |
| パケットの分割と組み立て | `PacketSplitter`・`PacketReassembler`・`PacketReadResult` |

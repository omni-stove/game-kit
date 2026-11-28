using System;

namespace GameKit.Core.Tests
{
    public sealed partial class GenreNeutralTypesTests
    {
        internal static readonly Type[] TelemetryTypes =
        {
            typeof(FlatJsonObject),
            typeof(HttpTelemetrySink),
            typeof(ITelemetrySink),
            typeof(JsonLinesTelemetrySink),
            typeof(PacketReadResult),
            typeof(PacketReassembler),
            typeof(PacketSplitter),
            typeof(ServerEventLog),
            typeof(TelemetryJson),
            typeof(TelemetryLog),
            typeof(TelemetryMatchSummary),
            typeof(TelemetryOrigin),
            typeof(TelemetryRecorder),
            typeof(TelemetrySink),
            typeof(TelemetrySinks),
            typeof(TelemetrySpec),
        };
    }
}

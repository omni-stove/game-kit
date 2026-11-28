using GameKit.Net;

namespace GameKit.Core.Tests
{
    public sealed partial class GameKitBoundaryTests
    {
        internal static readonly KitArea NetArea = new KitArea(
            "GameKit.Net",
            new[]
            {
                typeof(IMatchTransport),
                typeof(UdpMatchTransport),
                typeof(UdpTransportOptions),
                typeof(MessageReader),
                typeof(MessageWriter),
                typeof(IMessage),
                typeof(TransportEvent),
                typeof(ISnapshotEntity<>),
                typeof(SnapshotList<>),
                typeof(DeltaSnapshot<>),
                typeof(SnapshotHistory<>),
                typeof(SentSnapshotHistory<>),
                typeof(Same),
                typeof(EnumRange<>),
                typeof(InterpolationClock),
                typeof(RemoteTrack<>),
                typeof(MessageTable),
                typeof(MessageIdRange),
                typeof(MessageIdKind),
                typeof(ConnectionMessageIds),
                typeof(IMessageHandler),
                typeof(MessageHandler<>),
                typeof(MessageHandlerTable),
            },
            new[]
            {
                typeof(InterpolationClock),
                typeof(RemoteTrack<>),
                typeof(MessageTable),
                typeof(MessageIdRange),
                typeof(MessageIdKind),
                typeof(ConnectionMessageIds),
                typeof(IMessageHandler),
                typeof(MessageHandler<>),
                typeof(MessageHandlerTable),
                typeof(UdpMatchTransport),
                typeof(MessageReader),
                typeof(ISnapshotEntity<>),
                typeof(SnapshotList<>),
                typeof(DeltaSnapshot<>),
                typeof(SnapshotHistory<>),
                typeof(SentSnapshotHistory<>),
                typeof(Same),
                typeof(EnumRange<>),
            });
    }
}

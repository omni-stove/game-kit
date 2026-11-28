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
            },
            new[]
            {
                typeof(UdpMatchTransport),
                typeof(MessageReader),
            });
    }
}

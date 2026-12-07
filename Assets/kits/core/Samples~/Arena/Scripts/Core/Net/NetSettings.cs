using System;
using GameKit.Net;

namespace GameKit.Samples.Arena.Core.Net
{
    // 対戦の通信の値。ここには既定値だけを置き、ゲームはブートストラップの欄で替える。
    public sealed class NetSettings
    {
        public const ushort DefaultPort = 7790;
        public const int DefaultTickRate = 30;
        public const float DefaultDelayTicks = InterpolationClock.DefaultDelayTicks;

        public NetSettings(int tickRate = DefaultTickRate, float delayTicks = DefaultDelayTicks)
        {
            if (tickRate < 1 || tickRate > MatchStartMessage.MaxTickRate)
            {
                throw new ArgumentOutOfRangeException(nameof(tickRate), tickRate, "the tick rate must be 1-" + MatchStartMessage.MaxTickRate);
            }

            if (!(delayTicks >= 0f) || float.IsInfinity(delayTicks))
            {
                throw new ArgumentOutOfRangeException(nameof(delayTicks), delayTicks, "the delay must be a finite value of 0 or more");
            }

            TickRate = tickRate;
            DelayTicks = delayTicks;
        }

        public static NetSettings Default { get; } = new NetSettings();

        // 部屋を立てた側が 1 秒に送るスナップショットの数。入った側は部屋を立てた側の値に合わせる。
        public int TickRate { get; }

        // 入った側が表示を遅らせる tick の数。大きいほど届き方の揺れに強く、遅れて見える。
        public float DelayTicks { get; }

        public static UdpTransportOptions TransportOptions()
        {
            return new UdpTransportOptions
            {
                ConnectionKey = NetReasons.ConnectionKey,
                ProtocolMismatchReason = NetReasons.ProtocolMismatch,
            };
        }
    }
}

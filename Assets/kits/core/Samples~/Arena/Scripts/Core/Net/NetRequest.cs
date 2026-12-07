using System;
using System.Collections.Generic;
using GameKit.Core;

namespace GameKit.Samples.Arena.Core.Net
{
    public enum NetRole
    {
        Host,
        Guest,
    }

    // 部屋を立てるか入るか。画面を持たないビルドでも 2 つを同じ機械で対戦させられるよう、起動の引数からも作れる。
    public sealed class NetRequest
    {
        // 対戦は 2 機の UDP だけなので、専用サーバーとロビーのための引数は黙って捨てずに断り、書き違いに気付けるようにする。
        private static readonly string[] _unusedFlags =
        {
            NetLaunchOptions.EosServerFlag,
            NetLaunchOptions.RegisterLobbyFlag,
            NetLaunchOptions.MapFlag,
            NetLaunchOptions.BotsFlag,
            NetLaunchOptions.NetLatencyFlag,
            NetLaunchOptions.NetLossFlag,
            NetLaunchOptions.NetJitterFlag,
            NetLaunchOptions.DrainTimeoutFlag,
            NetLaunchOptions.LogFormatFlag,
        };

        public NetRequest(NetRole role, string address, ushort port)
        {
            if (role == NetRole.Guest && string.IsNullOrWhiteSpace(address))
            {
                throw new ArgumentException("joining needs the address of the host", nameof(address));
            }

            if (port == 0)
            {
                throw new ArgumentOutOfRangeException(nameof(port), port, "the port must be 1-65535");
            }

            Role = role;
            Address = string.IsNullOrWhiteSpace(address) ? string.Empty : address.Trim();
            Port = port;
        }

        public NetRole Role { get; }

        // 立てる側は待ち受けるアドレスで、空ならすべて。入る側は部屋を立てた機械のアドレス。
        public string Address { get; }

        public ushort Port { get; }

        public static NetRequest Host(ushort port) => new NetRequest(NetRole.Host, string.Empty, port);

        public static NetRequest Join(string address, ushort port) => new NetRequest(NetRole.Guest, address, port);

        // -mode server か -mode client が無ければ null。値が読めないか、使わない引数があれば ArgumentException。
        public static NetRequest FromArgs(IReadOnlyList<string> args, ushort defaultPort)
        {
            if (args == null)
            {
                throw new ArgumentNullException(nameof(args));
            }

            if (!NetLaunchOptions.HasModeFlag(args))
            {
                return null;
            }

            if (!NetLaunchOptions.TryParse(args, NetLaunchMode.Client, defaultPort, out var options, out var error))
            {
                throw new ArgumentException(error, nameof(args));
            }

            if (options.Transport != NetTransportKind.Udp)
            {
                throw new ArgumentException(
                    NetLaunchOptions.TransportFlag + " must be " + NetLaunchOptions.TransportName(NetTransportKind.Udp) + " for an arena match", nameof(args));
            }

            foreach (var flag in _unusedFlags)
            {
                if (NetLaunchOptions.HasFlag(args, flag))
                {
                    throw new ArgumentException(flag + " is not used by an arena match", nameof(args));
                }
            }

            if (options.Mode == NetLaunchMode.Client)
            {
                return Join(options.Address, options.Port);
            }

            // -address の無いサーバーを NetLaunchOptions の既定 (手元の機械だけ) で待ち受けさせないのは、別の機械から入れなくなるため。
            var listen = NetLaunchOptions.HasFlag(args, NetLaunchOptions.AddressFlag) ? options.Address : string.Empty;
            return new NetRequest(NetRole.Host, listen, options.Port);
        }
    }
}

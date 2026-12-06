using System;
using System.Globalization;

namespace Arena.Core.Net
{
    public enum NetRole
    {
        Host,
        Guest,
    }

    // 部屋を立てるか入るか。画面を持たないビルドでも 2 つを同じ機械で対戦させられるよう、起動の引数からも作れる。
    public sealed class NetRequest
    {
        public const string HostArgument = "-arenaHost";
        public const string JoinArgument = "-arenaJoin";
        public const string PortArgument = "-arenaPort";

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

        // -arenaHost か -arenaJoin <address> が無ければ null。両方あるか値が読めなければ ArgumentException。
        public static NetRequest FromArgs(string[] args, ushort defaultPort)
        {
            if (args == null)
            {
                throw new ArgumentNullException(nameof(args));
            }

            var host = false;
            string join = null;
            var port = defaultPort;
            for (var i = 0; i < args.Length; i++)
            {
                var arg = args[i];
                if (string.Equals(arg, HostArgument, StringComparison.Ordinal))
                {
                    host = true;
                }
                else if (string.Equals(arg, JoinArgument, StringComparison.Ordinal))
                {
                    join = ValueAfter(args, i, JoinArgument);
                    i++;
                }
                else if (string.Equals(arg, PortArgument, StringComparison.Ordinal))
                {
                    var text = ValueAfter(args, i, PortArgument);
                    if (!ushort.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out port) || port == 0)
                    {
                        throw new ArgumentException(PortArgument + " must be 1-65535 (got '" + text + "')", nameof(args));
                    }

                    i++;
                }
            }

            if (host && join != null)
            {
                throw new ArgumentException("give either " + HostArgument + " or " + JoinArgument + ", not both", nameof(args));
            }

            return host ? Host(port) : join != null ? Join(join, port) : null;
        }

        private static string ValueAfter(string[] args, int index, string name)
        {
            if (index + 1 >= args.Length || string.IsNullOrWhiteSpace(args[index + 1]) || args[index + 1].StartsWith("-", StringComparison.Ordinal))
            {
                throw new ArgumentException(name + " needs a value", nameof(args));
            }

            return args[index + 1];
        }
    }
}

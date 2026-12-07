using System;

namespace GameKit.Net
{
    public sealed class EosTransportOptions
    {
        // ソケット名はゲームが自分の名前を渡す値なので、ここにはどのゲームのものでもない名前を置く。
        public const string DefaultSocketName = "gamekit";

        // EOS のソケット名 (EOS_P2P_SocketId) の長さの上限。
        public const int MaxSocketNameLength = 32;

        // EOS はログインから P2P がつながるまで UDP より時間がかかるので、20 秒待つ。
        public const int DefaultConnectTimeoutMilliseconds = 20000;

        // サーバーは待ち受けを始める前にログインを済ませるので、つなぐ側より長く待つ。
        public const int DefaultSignInTimeoutMilliseconds = 30000;

        // EOS は閉じると送りかけのパケットを捨てうるので、切断の知らせを送ってもこちらからはすぐに閉じない。
        public const int DefaultCloseLingerMilliseconds = 3000;

        // 止めるのを長く引き延ばさないよう、止めるときは切るときより短く待つ。
        public const int DefaultShutdownLingerMilliseconds = 1000;

        public const int DefaultPingIntervalMilliseconds = 1000;

        private string _socketName = DefaultSocketName;
        private int _connectTimeoutMilliseconds = DefaultConnectTimeoutMilliseconds;
        private int _signInTimeoutMilliseconds = DefaultSignInTimeoutMilliseconds;
        private int _closeLingerMilliseconds = DefaultCloseLingerMilliseconds;
        private int _shutdownLingerMilliseconds = DefaultShutdownLingerMilliseconds;
        private int _pingIntervalMilliseconds = DefaultPingIntervalMilliseconds;

        // サーバーとクライアントで同じ値でなければつながらない。
        public string SocketName
        {
            get => _socketName;
            set
            {
                if (!IsValidSocketName(value))
                {
                    throw new ArgumentException(
                        "'" + value + "' is not 1-" + MaxSocketNameLength + " letters or digits", nameof(value));
                }

                _socketName = value;
            }
        }

        public int ConnectTimeoutMilliseconds
        {
            get => _connectTimeoutMilliseconds;
            set => _connectTimeoutMilliseconds = Positive(value);
        }

        public int SignInTimeoutMilliseconds
        {
            get => _signInTimeoutMilliseconds;
            set => _signInTimeoutMilliseconds = Positive(value);
        }

        public int CloseLingerMilliseconds
        {
            get => _closeLingerMilliseconds;
            set => _closeLingerMilliseconds = NotNegative(value);
        }

        public int ShutdownLingerMilliseconds
        {
            get => _shutdownLingerMilliseconds;
            set => _shutdownLingerMilliseconds = NotNegative(value);
        }

        public int PingIntervalMilliseconds
        {
            get => _pingIntervalMilliseconds;
            set => _pingIntervalMilliseconds = Positive(value);
        }

        public static bool IsValidSocketName(string socketName)
        {
            if (string.IsNullOrEmpty(socketName) || socketName.Length > MaxSocketNameLength)
            {
                return false;
            }

            foreach (var c in socketName)
            {
                // EOS は ASCII の英数字だけを受けるので、char.IsLetterOrDigit (全角も通す) は使わない
                if (!((c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z') || (c >= '0' && c <= '9')))
                {
                    return false;
                }
            }

            return true;
        }

        private static int Positive(int value)
        {
            if (value <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(value), value, "value must be positive");
            }

            return value;
        }

        private static int NotNegative(int value)
        {
            if (value < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(value), value, "value must not be negative");
            }

            return value;
        }
    }
}

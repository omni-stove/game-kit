using System;
using System.Collections.Generic;
using GameKit.Samples.Arena.Core;
using GameKit.Samples.Arena.Core.Net;
using GameKit.Core;
using GameKit.Net;

namespace GameKit.Samples.Arena.Runtime
{
    // UdpMatchTransport で人 2 人の 1 対 1 の部屋を立てるか入る。部屋を立てた側が NetSeats.HostRobotId、入った側が NetSeats.GuestRobotId の機体になる。
    public sealed class NetMatch : IDisposable
    {
        private readonly HostSession _host;
        private readonly GuestSession _guest;

        private NetMatch(HostSession host, GuestSession guest, NetRequest request)
        {
            _host = host;
            _guest = guest;
            Request = request;
            if (host != null)
            {
                host.Started += game => Started?.Invoke(game);
                host.Ended += winner => Ended?.Invoke(winner);
                host.Closed += reason => Closed?.Invoke(reason);
                host.Rejected += (reason, detail) => Rejected?.Invoke(reason, detail);
            }
            else
            {
                guest.Started += game => Started?.Invoke(game);
                guest.Ended += winner => Ended?.Invoke(winner);
                guest.Closed += reason => Closed?.Invoke(reason);
                guest.Rejected += (reason, detail) => Rejected?.Invoke(reason, detail);
            }
        }

        public event Action<Game> Started;

        // 引き分けなら null。両方の側が同じ値を受ける。
        public event Action<Side?> Ended;

        public event Action<string> Closed;

        public event Action<string, string> Rejected;

        public NetRequest Request { get; }

        public NetRole Role => Request.Role;

        public bool IsHost => Role == NetRole.Host;

        public int LocalRobotId => IsHost ? NetSeats.HostRobotId : NetSeats.GuestRobotId;

        // 部屋を立てた側は進めている試合、入った側は形を引くためだけの試合。始まるまでは null。
        public Game Game => IsHost ? _host.Game : _guest.Game;

        // 入った側が表示する様子。部屋を立てた側は Game をそのまま表示するので null。
        public MatchView View => _guest?.View;

        public bool HasEnded => IsHost ? _host.HasEnded : _guest.HasEnded;

        // 入った側は試合を進めないので、残り時間から数える。
        public double ElapsedSeconds
        {
            get
            {
                var game = Game;
                if (game == null)
                {
                    return 0d;
                }

                return IsHost ? game.ElapsedSeconds : Math.Max(0d, game.Content.Spec.TimeLimitSeconds - _guest.View.RemainingSeconds);
            }
        }

        // loadout は手元の機体の枠の id とパーツの id の組。transport を渡さなければ UdpMatchTransport を作る。開けなければ transport を閉じてから例外を返す。
        public static NetMatch Open(
            NetRequest request,
            Content content,
            string robotId,
            IReadOnlyList<EquippedItem> loadout,
            string stageId,
            NetSettings settings,
            IMatchTransport transport = null)
        {
            if (request == null)
            {
                throw new ArgumentNullException(nameof(request));
            }

            transport ??= new UdpMatchTransport(NetSettings.TransportOptions());
            try
            {
                if (request.Role == NetRole.Host)
                {
                    var host = new HostSession(transport, content, robotId, loadout, stageId, settings);
                    host.Open(request.Address, request.Port);
                    return new NetMatch(host, null, request);
                }

                var guest = new GuestSession(transport, content, robotId, loadout, settings);
                guest.Join(request.Address, request.Port);
                return new NetMatch(null, guest, request);
            }
            catch
            {
                transport.Dispose();
                throw;
            }
        }

        // 毎フレーム 1 度呼ぶ。部屋を立てた側は local と相手の入力で試合を進め、入った側は local を送って View を進める。
        public void Update(InputFrame local, float deltaSeconds)
        {
            if (IsHost)
            {
                _host.Update(local, deltaSeconds);
            }
            else
            {
                _guest.Update(local, deltaSeconds);
            }
        }

        public void Dispose()
        {
            _host?.Dispose();
            _guest?.Dispose();
        }
    }
}

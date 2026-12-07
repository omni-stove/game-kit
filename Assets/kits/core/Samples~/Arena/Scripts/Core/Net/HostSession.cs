using System;
using System.Collections.Generic;
using System.Numerics;
using GameKit.Core;
using GameKit.Net;

namespace GameKit.Samples.Arena.Core.Net
{
    // 部屋を立てた側。Game を進める正本をここだけに置き、入った側の入力を NetSeats.GuestRobotId の機体に渡して、機体と弾の様子をスナップショットで送る。
    // Unity に依存させないのは、通信路を差し替えて dotnet のテストで 2 つの側を機器無しにつなぐため。
    public sealed class HostSession : IDisposable
    {
        private readonly IMatchTransport _transport;
        private readonly Content _content;
        private readonly string _robotId;
        private readonly RobotBuild _build;
        private readonly string _stageId;
        private readonly NetSettings _settings;
        private readonly MessageTable _incoming = new MessageTable(new IMessage[] { new GuestHelloMessage(), new GuestInputMessage() });
        private readonly MessageWriter _writer = new MessageWriter();
        private readonly SentSnapshotHistory<ArenaSnapshot> _sent = new SentSnapshotHistory<ArenaSnapshot>();
        private readonly SnapshotMessage _snapshotMessage = new SnapshotMessage();
        private readonly MatchEndedMessage _endedMessage = new MatchEndedMessage();
        private readonly ShotIds _shotIds = new ShotIds();
        private readonly ButtonLatch _guestButtons = new ButtonLatch();
        private readonly InputFrame[] _inputs = new InputFrame[2];
        private Vector2 _guestMove;
        private ConnectionId _guest;
        private int _lastSequence = -1;
        private float _sendClock;
        private bool _endSent;
        private bool _disposed;

        // loadout は手元の機体の枠の id とパーツの id の組。
        public HostSession(IMatchTransport transport, Content content, string robotId, IReadOnlyList<EquippedItem> loadout, string stageId, NetSettings settings = null)
        {
            _transport = transport ?? throw new ArgumentNullException(nameof(transport));
            _content = content ?? throw new ArgumentNullException(nameof(content));
            if (RemoteLoadout.Check(content, robotId, loadout, out var build, out var detail) != null)
            {
                throw new ArgumentException("the host's own robot cannot be built: " + detail, nameof(loadout));
            }

            if (stageId == null || !content.HasStage(stageId))
            {
                throw new ArgumentException("no stage '" + (stageId ?? string.Empty) + "'", nameof(stageId));
            }

            _robotId = robotId;
            _build = build;
            _stageId = stageId;
            _settings = settings ?? NetSettings.Default;
        }

        // 入った側の組を受け入れ、試合を始めたとき。Game はもう Start してある。
        public event Action<Game> Started;

        // 引き分けなら null。
        public event Action<Side?> Ended;

        // 試合を始めた後に入った側との接続が切れたとき。理由は NetReasons か通信路の理由。
        public event Action<string> Closed;

        // 入った側を断ったとき。1 つ目は NetReasons の理由、2 つ目はログに出す説明。試合の前に断ったなら部屋は開いたまま次を待つ。
        public event Action<string, string> Rejected;

        public Game Game { get; private set; }

        public bool HasGuest => _guest.IsValid;

        public bool HasEnded => _endSent;

        // 最後に送ったスナップショットの tick。まだ送っていなければ -1。
        public int Tick { get; private set; } = SnapshotHistory<ArenaSnapshot>.NoTick;

        public int AckedTick => _sent.AckedTick;

        public void Open(string address, ushort port)
        {
            ThrowIfDisposed();
            _transport.Listen(address, port);
        }

        // 毎フレーム 1 度呼ぶ。届いたものを読み、試合の間は hostInput と入った側の入力で Game を進め、送る時刻ならスナップショットを送る。
        public void Update(InputFrame hostInput, float deltaSeconds)
        {
            ThrowIfDisposed();
            if (!(deltaSeconds >= 0f) || float.IsInfinity(deltaSeconds))
            {
                throw new ArgumentOutOfRangeException(nameof(deltaSeconds), deltaSeconds, "deltaSeconds must be finite and not negative");
            }

            Poll();
            if (Game == null || !_guest.IsValid || _endSent)
            {
                return;
            }

            if (Game.State == GameModeState.Playing)
            {
                _inputs[NetSeats.HostRobotId] = hostInput;
                _inputs[NetSeats.GuestRobotId] = InputBits.Frame(_guestMove, _guestButtons.Take());
                Game.Step(_inputs, deltaSeconds);
            }

            if (Game.State == GameModeState.Ended)
            {
                // 決着の直後の様子を先に送り、入った側が決着を受けたときに最後の当たりまで見えているようにする。
                SendSnapshot();
                _endedMessage.Winner = Game.Winner;
                Send(_endedMessage, TransportChannel.Reliable);
                _endSent = true;
                Ended?.Invoke(Game.Winner);
                return;
            }

            var interval = 1f / _settings.TickRate;
            _sendClock += deltaSeconds;
            if (_sendClock >= interval)
            {
                // 止まった後の長いフレームで遅れた分をまとめて送らないよう、持ち越しは 1 回分までにする。
                _sendClock = Math.Min(_sendClock - interval, interval);
                SendSnapshot();
            }
        }

        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            _guest = ConnectionId.None;
            _transport.Shutdown(NetReasons.Left);
            _transport.Dispose();
        }

        private void Poll()
        {
            while (!_disposed && _transport.TryReceive(out var e))
            {
                switch (e.Kind)
                {
                    case TransportEventKind.Connected:
                        if (_guest.IsValid || Game != null)
                        {
                            _transport.Disconnect(e.Connection, NetReasons.RoomFull);
                        }
                        else
                        {
                            _guest = e.Connection;
                        }

                        break;
                    case TransportEventKind.Disconnected:
                        // 試合の前に抜けた相手なら、部屋を開いたまま次に入る相手を待つ。
                        if (e.Connection == _guest)
                        {
                            _guest = ConnectionId.None;
                            if (Game != null)
                            {
                                Closed?.Invoke(e.Reason);
                            }
                        }

                        break;
                    case TransportEventKind.Data:
                        if (e.Connection == _guest)
                        {
                            Receive(e.Payload);
                        }

                        break;
                }
            }
        }

        private void Receive(ArraySegment<byte> payload)
        {
            IMessage message;
            try
            {
                message = _incoming.Read(payload);
            }
            catch (MessageReadException e)
            {
                Reject(NetReasons.BadMessage, e.Message);
                return;
            }

            switch (message)
            {
                case GuestHelloMessage hello:
                    if (Game != null)
                    {
                        Reject(NetReasons.BadMessage, "the guest sent its loadout twice");
                        return;
                    }

                    Begin(hello);
                    break;
                case GuestInputMessage input:
                    if (Game == null)
                    {
                        return;
                    }

                    _sent.Acknowledge(input.AckTick);
                    if (input.Sequence > _lastSequence)
                    {
                        _lastSequence = input.Sequence;
                        _guestMove = input.Input.Move;
                        _guestButtons.Add(InputBits.Of(input.Input));
                    }

                    break;
            }
        }

        private void Begin(GuestHelloMessage hello)
        {
            var reason = RemoteLoadout.Check(_content, hello.RobotId, hello.Loadout, out var guestBuild, out var detail);
            if (reason != null)
            {
                Reject(reason, detail);
                return;
            }

            Game = new Game(_content, NetSeats.Entrants(_robotId, _build, hello.RobotId, guestBuild), _stageId);
            Send(
                new MatchStartMessage
                {
                    StageId = _stageId,
                    HostRobotId = _robotId,
                    HostLoadout = _build.Equipped,
                    TickRate = _settings.TickRate,
                },
                TransportChannel.Reliable);
            Game.Start();

            // 最初のフレームで様子を送り、入った側が始めから機体を出せるようにする。
            _sendClock = 1f / _settings.TickRate;
            Started?.Invoke(Game);
        }

        private void SendSnapshot()
        {
            var tick = Tick + 1;
            var snapshot = _sent.Next(tick);
            snapshot.Capture(Game, _shotIds);
            snapshot.Tick = tick;
            snapshot.Baseline = _sent.Baseline(tick);
            _snapshotMessage.Snapshot = snapshot;
            _writer.Reset();
            _writer.WriteMessage(_snapshotMessage);

            // 弾が多くて UDP 1 つに収まらないときは、落とさずに分けて送る届け方へ回す。遅れても抜けた見た目にはならない。
            var channel = _writer.Length <= _transport.GetMaxPayloadSize(TransportChannel.Unreliable)
                ? TransportChannel.Unreliable
                : TransportChannel.Reliable;
            _transport.Send(_guest, channel, _writer.AsSegment());
            Tick = tick;
        }

        private void Send(IMessage message, TransportChannel channel)
        {
            _writer.Reset();
            _writer.WriteMessage(message);
            _transport.Send(_guest, channel, _writer.AsSegment());
        }

        private void Reject(string reason, string detail)
        {
            var guest = _guest;
            _guest = ConnectionId.None;
            Rejected?.Invoke(reason, detail);
            _transport.Disconnect(guest, reason);
            if (Game != null)
            {
                Closed?.Invoke(reason);
            }
        }

        private void ThrowIfDisposed()
        {
            if (_disposed)
            {
                throw new ObjectDisposedException(nameof(HostSession));
            }
        }
    }
}

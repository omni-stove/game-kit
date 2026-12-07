using System;
using System.Collections.Generic;
using System.Numerics;
using GameKit.Core;
using GameKit.Net;

namespace GameKit.Samples.Arena.Core.Net
{
    // 入った側。Game は進めず、ステージと機体の形を引くためだけに作る。表示は届いたスナップショットを補間した View から作る。
    public sealed class GuestSession : IDisposable
    {
        private readonly IMatchTransport _transport;
        private readonly Content _content;
        private readonly string _robotId;
        private readonly RobotBuild _build;
        private readonly NetSettings _settings;
        private readonly MessageTable _incoming = new MessageTable(new IMessage[] { new MatchStartMessage(), new SnapshotMessage(), new MatchEndedMessage() });
        private readonly MessageWriter _writer = new MessageWriter();
        private readonly SnapshotHistory<ArenaSnapshot> _history = new SnapshotHistory<ArenaSnapshot>();
        private readonly GuestInputMessage _inputMessage = new GuestInputMessage();
        private readonly ButtonLatch _buttons = new ButtonLatch();
        private Vector2 _move;
        private InterpolationClock _clock;
        private ConnectionId _host;
        private int _sequence;
        private float _sendClock;
        private bool _closed;
        private bool _disposed;

        // loadout は手元の機体の枠の id とパーツの id の組。
        public GuestSession(IMatchTransport transport, Content content, string robotId, IReadOnlyList<EquippedItem> loadout, NetSettings settings = null)
        {
            _transport = transport ?? throw new ArgumentNullException(nameof(transport));
            _content = content ?? throw new ArgumentNullException(nameof(content));
            if (RemoteLoadout.Check(content, robotId, loadout, out var build, out var detail) != null)
            {
                throw new ArgumentException("the guest's own robot cannot be built: " + detail, nameof(loadout));
            }

            _robotId = robotId;
            _build = build;
            _settings = settings ?? NetSettings.Default;
        }

        // 部屋を立てた側の組を受け入れ、試合の形を作ったとき。この Game は進めない。
        public event Action<Game> Started;

        // 引き分けなら null。
        public event Action<Side?> Ended;

        // 部屋を立てた側との接続が切れたか、つなげなかったとき。理由は NetReasons か通信路の理由。
        public event Action<string> Closed;

        // 部屋を立てた側の組か届いたものを断ったとき。1 つ目は NetReasons の理由、2 つ目はログに出す説明。
        public event Action<string, string> Rejected;

        public Game Game { get; private set; }

        public MatchView View { get; } = new MatchView();

        public bool IsConnected => _host.IsValid;

        public bool HasEnded { get; private set; }

        // 引き分けか決着していなければ null。
        public Side? Winner { get; private set; }

        public int LatestTick => _history.LatestTick;

        public void Join(string address, ushort port)
        {
            ThrowIfDisposed();
            _transport.Connect(address, port);
        }

        // 毎フレーム 1 度呼ぶ。届いたものを読み、試合の間は手元の入力を送る時刻に送り、View を表示の時刻へ進める。
        public void Update(InputFrame localInput, float deltaSeconds)
        {
            ThrowIfDisposed();
            if (!(deltaSeconds >= 0f) || float.IsInfinity(deltaSeconds))
            {
                throw new ArgumentOutOfRangeException(nameof(deltaSeconds), deltaSeconds, "deltaSeconds must be finite and not negative");
            }

            Poll();
            if (Game == null || !_host.IsValid)
            {
                return;
            }

            if (!HasEnded)
            {
                _move = localInput.Move;
                _buttons.Add(InputBits.Of(localInput));
                var interval = 1f / _clock.TickRate;
                _sendClock += deltaSeconds;
                if (_sendClock >= interval)
                {
                    _sendClock = Math.Min(_sendClock - interval, interval);
                    SendInput();
                }
            }

            UpdateView(deltaSeconds);
        }

        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            _host = ConnectionId.None;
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
                        _host = e.Connection;
                        Send(new GuestHelloMessage { RobotId = _robotId, Loadout = _build.Equipped }, TransportChannel.Reliable);
                        break;
                    case TransportEventKind.Disconnected:
                        // つなぐ側の接続は 1 つだけなので、つながる前に諦めた知らせもここで受ける。
                        _host = ConnectionId.None;
                        Close(e.Reason);
                        break;
                    case TransportEventKind.Data:
                        if (e.Connection == _host)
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
                case MatchStartMessage start:
                    if (Game != null)
                    {
                        Reject(NetReasons.BadMessage, "the host started the match twice");
                        return;
                    }

                    Begin(start);
                    break;
                case SnapshotMessage snapshot:
                    if (Game != null)
                    {
                        _history.Add(snapshot.Snapshot);
                    }

                    break;
                case MatchEndedMessage ended:
                    if (Game != null && !HasEnded)
                    {
                        HasEnded = true;
                        Winner = ended.Winner;
                        Ended?.Invoke(Winner);
                    }

                    break;
            }
        }

        private void Begin(MatchStartMessage start)
        {
            var reason = RemoteLoadout.Check(_content, start.HostRobotId, start.HostLoadout, out var hostBuild, out var detail);
            if (reason == null && !_content.HasStage(start.StageId))
            {
                reason = NetReasons.UnknownStage;
                detail = "no stage '" + start.StageId + "'";
            }

            if (reason != null)
            {
                Reject(reason, detail);
                return;
            }

            Game = new Game(_content, NetSeats.Entrants(start.HostRobotId, hostBuild, _robotId, _build), start.StageId);
            _clock = new InterpolationClock(start.TickRate, _settings.DelayTicks);
            _sendClock = 0f;
            Started?.Invoke(Game);
        }

        private void SendInput()
        {
            _inputMessage.Sequence = _sequence;
            _inputMessage.AckTick = _history.LatestTick;
            _inputMessage.Input = InputBits.Frame(_move, _buttons.Take());
            _sequence = _sequence == int.MaxValue ? 0 : _sequence + 1;
            Send(_inputMessage, TransportChannel.Unreliable);
        }

        private void UpdateView(float deltaSeconds)
        {
            var newest = _history.LatestTick;
            if (newest < 0)
            {
                return;
            }

            _clock.Advance(deltaSeconds, newest);
            var render = _clock.RenderTick;
            var oldest = Math.Max(0, newest - _history.Capacity + 1);
            var floor = (int)Math.Max(oldest - 1, Math.Min(newest, Math.Floor(render)));

            ArenaSnapshot from = null;
            var fromTick = SnapshotHistory<ArenaSnapshot>.NoTick;
            for (var tick = floor; tick >= oldest; tick--)
            {
                if (_history.TryGet(tick, out from))
                {
                    fromTick = tick;
                    break;
                }
            }

            ArenaSnapshot to = null;
            var toTick = SnapshotHistory<ArenaSnapshot>.NoTick;
            for (var tick = Math.Max(fromTick + 1, oldest); tick <= newest; tick++)
            {
                if (_history.TryGet(tick, out to))
                {
                    toTick = tick;
                    break;
                }
            }

            // 表示の時刻より前のものが残っていなければ、残っている最も古いものをそのまま出す。
            if (from == null)
            {
                if (to != null)
                {
                    View.Blend(to, to, 0f);
                }

                return;
            }

            if (to == null)
            {
                View.Blend(from, from, 0f);
                return;
            }

            View.Blend(from, to, (float)((render - fromTick) / (toTick - fromTick)));
        }

        private void Send(IMessage message, TransportChannel channel)
        {
            _writer.Reset();
            _writer.WriteMessage(message);
            _transport.Send(_host, channel, _writer.AsSegment());
        }

        private void Reject(string reason, string detail)
        {
            var host = _host;
            _host = ConnectionId.None;
            Rejected?.Invoke(reason, detail);
            _transport.Disconnect(host, reason);
            Close(reason);
        }

        private void Close(string reason)
        {
            if (_closed)
            {
                return;
            }

            _closed = true;
            Closed?.Invoke(reason);
        }

        private void ThrowIfDisposed()
        {
            if (_disposed)
            {
                throw new ObjectDisposedException(nameof(GuestSession));
            }
        }
    }
}

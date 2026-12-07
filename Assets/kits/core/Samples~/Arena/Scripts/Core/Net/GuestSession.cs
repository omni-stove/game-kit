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
        private readonly RemoteTrack<Frame> _track = new RemoteTrack<Frame>(Frame.Between, SnapshotHistory<ArenaSnapshot>.DefaultCapacity);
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
                        // Add が返すのはそれまでで最も新しいものだけなので、遅れて届いた古い tick は補間に使わない。
                        var kept = _history.Add(snapshot.Snapshot);
                        if (kept != null)
                        {
                            _track.Record(kept.Tick, Frame.At(kept));
                        }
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
            if (!_track.TrySample(_clock.RenderTick, out var frame))
            {
                return;
            }

            // 記録が指すスナップショットは SnapshotHistory が tick の剰余の位置で使い回すので、別の tick に替わっていたら使わない。
            var from = frame.From.Tick == frame.FromTick ? frame.From : null;
            var to = frame.To.Tick == frame.ToTick ? frame.To : null;
            if (from != null)
            {
                View.Blend(from, to ?? from, to != null ? frame.T : 0f);
            }
            else if (to != null)
            {
                View.Blend(to, to, 0f);
            }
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

        // 間の様子を毎フレーム新しいスナップショットとして作らず、MatchView.Blend に渡す 2 つと割合だけを持つ。
        private readonly struct Frame
        {
            private Frame(ArenaSnapshot from, int fromTick, ArenaSnapshot to, int toTick, float t)
            {
                From = from;
                FromTick = fromTick;
                To = to;
                ToTick = toTick;
                T = t;
            }

            public ArenaSnapshot From { get; }

            public int FromTick { get; }

            public ArenaSnapshot To { get; }

            public int ToTick { get; }

            public float T { get; }

            public static Frame At(ArenaSnapshot snapshot)
            {
                return new Frame(snapshot, snapshot.Tick, snapshot, snapshot.Tick, 0f);
            }

            public static Frame Between(Frame before, Frame after, float t)
            {
                return new Frame(before.From, before.FromTick, after.From, after.FromTick, t);
            }
        }
    }
}

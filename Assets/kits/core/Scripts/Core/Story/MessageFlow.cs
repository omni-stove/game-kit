using System;

namespace GameKit.Core
{
    // 文字送り・バックログ・既読・オート・スキップを 1 つの台詞の上でまとめて決める。画面を持たないので、窓の見た目はゲームが自由に替えられる。
    public sealed class MessageFlow
    {
        private MessageSkipMode _skip;
        private float _waited;

        public MessageFlow(MessageSpec spec = null, StoryReadLog readLog = null, Backlog backlog = null)
        {
            Spec = spec ?? MessageSpec.Default;
            ReadLog = readLog ?? new StoryReadLog();
            Backlog = backlog ?? new Backlog(Spec.BacklogCapacity);
            Typewriter = new Typewriter(Spec.Typewriter);
        }

        public event Action SkipStopped;

        public MessageSpec Spec { get; }

        // 設定画面で速さを変えるときは Typewriter.Spec を替える。
        public Typewriter Typewriter { get; }

        public StoryReadLog ReadLog { get; }

        public Backlog Backlog { get; }

        public bool Auto { get; set; }

        // 未読の台詞を見せている間に ReadOnly にしても、その台詞は飛ばさずにスキップを止める。
        public MessageSkipMode Skip
        {
            get => _skip;
            set
            {
                _skip = SpecGuard.Defined(value, nameof(value));
                _waited = 0f;
                if (_skip == MessageSkipMode.Off || !HasLine)
                {
                    return;
                }

                if (_skip == MessageSkipMode.ReadOnly && !WasRead)
                {
                    StopSkipping();
                    return;
                }

                Typewriter.Complete();
            }
        }

        public bool IsSkipping => _skip != MessageSkipMode.Off;

        public bool HasLine { get; private set; }

        public string ScriptId { get; private set; } = string.Empty;

        public int Index { get; private set; } = -1;

        public StoryLine Line { get; private set; }

        // 見せる前に既読だったか
        public bool WasRead { get; private set; }

        public bool IsWaitingForAdvance => HasLine && Typewriter.IsComplete;

        // text は LineKey から引いた今の言語の文。文字送りは文字の数と句読点で決まるので、キーでなく文で受け取る。
        public void Show(string scriptId, int index, StoryLine line, string text)
        {
            var id = SpecLists.Id(scriptId, nameof(scriptId));
            SpecGuard.NonNegative(index, nameof(index));
            Line = line ?? throw new ArgumentNullException(nameof(line));
            if (text == null)
            {
                throw new ArgumentNullException(nameof(text));
            }

            ScriptId = id;
            Index = index;
            WasRead = ReadLog.IsRead(id, index);
            ReadLog.MarkRead(id, index);
            Backlog.Add(line.LineKey, line.SpeakerKey);
            Typewriter.Begin(text);
            HasLine = true;
            _waited = 0f;

            if (_skip == MessageSkipMode.ReadOnly && !WasRead)
            {
                StopSkipping();
            }

            if (IsSkipping)
            {
                Typewriter.Complete();
            }
        }

        public MessagePress Press()
        {
            if (!HasLine)
            {
                return MessagePress.None;
            }

            if (IsSkipping)
            {
                StopSkipping();
                return MessagePress.StoppedSkipping;
            }

            if (!Typewriter.IsComplete)
            {
                Typewriter.Complete();
                _waited = 0f;
                return MessagePress.ShowedAll;
            }

            Clear();
            return MessagePress.Advance;
        }

        // true を返したら、呼び出し側が台詞を送る。1 回の Tick で送るのは 1 つの台詞だけにする。
        public bool Tick(float seconds)
        {
            SpecGuard.NonNegativeFinite(seconds, nameof(seconds));
            if (!HasLine)
            {
                return false;
            }

            var wasComplete = Typewriter.IsComplete;
            Typewriter.Tick(seconds);
            if (IsSkipping)
            {
                _waited += seconds;
                return _waited >= Spec.SkipIntervalSeconds && Release();
            }

            if (!Auto || !Typewriter.IsComplete)
            {
                return false;
            }

            // 全文が出たのがこの Tick の途中なら、出てから後の分だけを待ちに数える。
            _waited += wasComplete ? seconds : Math.Max(0f, Typewriter.Elapsed - Typewriter.Duration);
            return _waited >= Spec.AutoWaitSeconds && Release();
        }

        public void StopSkipping()
        {
            if (_skip == MessageSkipMode.Off)
            {
                return;
            }

            _skip = MessageSkipMode.Off;
            _waited = 0f;
            SkipStopped?.Invoke();
        }

        // 台詞を見せ終えた (選択肢や待ちへ移った) ときに呼ぶ。
        public void Clear()
        {
            HasLine = false;
            Line = null;
            _waited = 0f;
        }

        private bool Release()
        {
            Clear();
            return true;
        }
    }
}

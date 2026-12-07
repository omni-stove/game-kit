using System;
using System.Collections.Generic;
using System.Globalization;

namespace GameKit.Core
{
    public sealed class StoryScriptRunner
    {
        // 飛び先だけで回り続けるスクリプトで止まらなくならないよう、1 回に続けて実行する命令の数に上限を置く。
        public const int MaxCommandsPerRun = 100000;

        private IReadOnlyList<StoryOption> _options = Array.Empty<StoryOption>();
        private bool _running;

        public StoryScriptRunner(StoryScript script, StoryFlags flags, StoryCommandSet commands = null, StoryFlagRules rules = null, IStoryItems items = null)
        {
            Script = script ?? throw new ArgumentNullException(nameof(script));
            Flags = flags ?? throw new ArgumentNullException(nameof(flags));
            Commands = commands ?? StoryCommandSet.Default;
            Rules = rules ?? StoryFlagRules.Default;
            Items = items;
            Commands.Check(script, Rules, items != null);
        }

        public event Action<StoryLine> LineShown;

        // 渡すのは今のフラグで出せる選択肢だけ
        public event Action<IReadOnlyList<StoryOption>> ChoicesShown;

        public event Action<StoryCommand> Suspended;

        public event Action Finished;

        public StoryScript Script { get; }

        public StoryFlags Flags { get; }

        public StoryCommandSet Commands { get; }

        public StoryFlagRules Rules { get; }

        // null なら授受の命令を持つスクリプトは渡せない。
        public IStoryItems Items { get; }

        public StoryRunnerState State { get; private set; }

        // 止まっている命令の位置。既読の記録とセーブはこの位置で覚える。終えていれば命令の数。
        public int Index { get; private set; }

        public StoryCommand Current => Index >= 0 && Index < Script.Commands.Count ? Script.Commands[Index] : null;

        // 台詞を見せていなければ null
        public StoryLine Line { get; private set; }

        // 選ぶ番号が見せた一覧とずれないよう、選択肢に入った時のフラグで絞った一覧を選び終えるまで変えない。
        public IReadOnlyList<StoryOption> Options => _options;

        public float WaitRemaining { get; private set; }

        public bool IsFinished => State == StoryRunnerState.Finished;

        // セーブから戻すときも、途中の位置から始める。
        public void Start(int index = 0)
        {
            if (index < 0 || index > Script.Commands.Count)
            {
                throw new ArgumentOutOfRangeException(nameof(index), index, "index must be between 0 and the number of commands");
            }

            RunFrom(index);
        }

        public void Start(string label)
        {
            var index = Script.IndexOf(label);
            if (index < 0)
            {
                throw new ArgumentException("script '" + Script.Id + "' has no label '" + label + "'", nameof(label));
            }

            RunFrom(index);
        }

        public StoryRefusal Advance()
        {
            var refusal = Expect(StoryRunnerState.Line);
            if (refusal == StoryRefusal.None)
            {
                RunFrom(Index + 1);
            }

            return refusal;
        }

        // index は Options の中の番号で、命令に書いた全部の選択肢の中の番号ではない。
        public StoryRefusal Choose(int index)
        {
            var refusal = Expect(StoryRunnerState.Choice);
            if (refusal != StoryRefusal.None)
            {
                return refusal;
            }

            if (index < 0 || index >= _options.Count)
            {
                return StoryRefusal.UnknownChoice;
            }

            var option = _options[index];
            foreach (var change in option.Changes)
            {
                Rules.Apply(Flags, change);
            }

            RunFrom(option.To.Length == 0 ? Index + 1 : Target(option.To));
            return StoryRefusal.None;
        }

        public StoryRefusal Tick(float seconds)
        {
            SpecGuard.NonNegativeFinite(seconds, nameof(seconds));
            var refusal = Expect(StoryRunnerState.Waiting);
            if (refusal != StoryRefusal.None)
            {
                return refusal;
            }

            WaitRemaining = Math.Max(0f, WaitRemaining - seconds);
            if (WaitRemaining <= 0f)
            {
                RunFrom(Index + 1);
            }

            return StoryRefusal.None;
        }

        // to を渡すとそのラベルへ飛び、渡さなければ止めた命令の次へ進む。
        public StoryRefusal Resume(string to = null)
        {
            var refusal = Expect(StoryRunnerState.Suspended);
            if (refusal != StoryRefusal.None)
            {
                return refusal;
            }

            var label = SpecGuard.ReferenceId(to);
            if (label.Length == 0)
            {
                RunFrom(Index + 1);
                return StoryRefusal.None;
            }

            var target = Script.IndexOf(label);
            if (target < 0)
            {
                throw new ArgumentException("script '" + Script.Id + "' has no label '" + label + "'", nameof(to));
            }

            RunFrom(target);
            return StoryRefusal.None;
        }

        // 飛ばしても選ぶ分岐は決まらないので、選択肢では止まり、選択肢の最中には断る。
        // until に着いたら飛ばすのをやめてその命令から今までどおり走らせ、止まる状態を新しく増やさない。
        public StoryRefusal SkipEvent(string until = null)
        {
            var refusal = Expect(State == StoryRunnerState.Line || State == StoryRunnerState.Waiting || State == StoryRunnerState.Suspended);
            if (refusal != StoryRefusal.None)
            {
                return refusal;
            }

            var label = SpecGuard.ReferenceId(until);
            var stopAt = -1;
            if (label.Length > 0)
            {
                stopAt = Script.IndexOf(label);
                if (stopAt < 0)
                {
                    throw new ArgumentException("script '" + Script.Id + "' has no label '" + label + "'", nameof(until));
                }
            }

            SkipReachedUntil = false;
            RunFrom(Index + 1, true, stopAt);
            return StoryRefusal.None;
        }

        // 直前の SkipEvent が until の位置を実際に通ったか。位置の比較では jump で飛び越えた場合と見分けられない。
        public bool SkipReachedUntil { get; private set; }

        private StoryRefusal Expect(StoryRunnerState state)
        {
            return Expect(State == state);
        }

        private StoryRefusal Expect(bool expected)
        {
            if (_running)
            {
                throw new InvalidOperationException("script '" + Script.Id + "' is running a command; a command must return a step instead of moving the runner");
            }

            return expected ? StoryRefusal.None
                : State == StoryRunnerState.NotStarted ? StoryRefusal.NotStarted
                : State == StoryRunnerState.Finished ? StoryRefusal.Finished
                : StoryRefusal.WrongState;
        }

        private void RunFrom(int index, bool skipping = false, int until = -1)
        {
            if (_running)
            {
                throw new InvalidOperationException("script '" + Script.Id + "' is running a command; a command must return a step instead of moving the runner");
            }

            Line = null;
            _options = Array.Empty<StoryOption>();
            WaitRemaining = 0f;
            _running = true;
            try
            {
                RunUntilStop(index, skipping, until);
            }
            finally
            {
                _running = false;
            }

            // 購読先が続けて Advance や Choose を呼んでもよいよう、状態を決めて実行を抜けてから知らせる。
            switch (State)
            {
                case StoryRunnerState.Line:
                    LineShown?.Invoke(Line);
                    break;
                case StoryRunnerState.Choice:
                    ChoicesShown?.Invoke(_options);
                    break;
                case StoryRunnerState.Suspended:
                    Suspended?.Invoke(Current);
                    break;
                case StoryRunnerState.Finished:
                    Finished?.Invoke();
                    break;
            }
        }

        private void RunUntilStop(int index, bool skipping, int until)
        {
            for (var count = 0; ; count++)
            {
                if (index >= Script.Commands.Count)
                {
                    Finish();
                    return;
                }

                if (count >= MaxCommandsPerRun)
                {
                    throw new InvalidOperationException(
                        "script '" + Script.Id + "' ran " + MaxCommandsPerRun.ToString(CultureInfo.InvariantCulture)
                        + " commands without stopping; a jump probably loops without a line, choice or wait");
                }

                if (index == until)
                {
                    SkipReachedUntil = true;
                    skipping = false;
                }

                Index = index;
                var command = Script.Commands[index];
                var step = Commands.Find(command.Type).Run(command, this);
                switch (step.Kind)
                {
                    case StoryStepKind.Next:
                        index++;
                        break;
                    case StoryStepKind.Jump:
                        index = Target(step.Label);
                        break;
                    case StoryStepKind.Line:
                        if (skipping)
                        {
                            index++;
                            break;
                        }

                        Line = step.Line;
                        State = StoryRunnerState.Line;
                        return;
                    case StoryStepKind.Choice:
                        _options = Available(step.Options);

                        // 出せる選択肢が 1 つも無ければ、選べずに止まらないよう次の命令へ進む。
                        if (_options.Count == 0)
                        {
                            index++;
                            break;
                        }

                        State = StoryRunnerState.Choice;
                        return;
                    case StoryStepKind.Wait:
                        if (step.Seconds <= 0f || skipping)
                        {
                            index++;
                            break;
                        }

                        WaitRemaining = step.Seconds;
                        State = StoryRunnerState.Waiting;
                        return;
                    case StoryStepKind.Suspend:
                        State = StoryRunnerState.Suspended;
                        return;
                    default:
                        Finish();
                        return;
                }
            }
        }

        // ゲームの命令が返す飛び先は読み込みで確かめられないので、飛ぶときにも確かめる。
        private int Target(string label)
        {
            var target = Script.IndexOf(label);
            if (target < 0)
            {
                var command = Current;
                throw new InvalidOperationException(
                    "script '" + Script.Id + "' command " + Index.ToString(CultureInfo.InvariantCulture) + " (" + (command == null ? "none" : command.Type)
                    + ") goes to the unknown label '" + label + "'");
            }

            return target;
        }

        private void Finish()
        {
            Index = Script.Commands.Count;
            State = StoryRunnerState.Finished;
        }

        private System.Collections.ObjectModel.ReadOnlyCollection<StoryOption> Available(IReadOnlyList<StoryOption> options)
        {
            var available = new List<StoryOption>(options.Count);
            foreach (var option in options)
            {
                if (Rules.PassesAll(Flags, option.Conditions))
                {
                    available.Add(option);
                }
            }

            return available.AsReadOnly();
        }
    }
}

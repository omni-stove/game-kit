using System;
using System.Collections.Generic;
using GameKit.Core;

namespace Adv.Core
{
    // ゲームは StageStarted で PartStarted と ScriptStarted を購読し、証言・空欄と揺さぶりなどのスクリプトを出す。
    // 遊び手の操作は ConfrontationRefusal で断り、例外にしない。
    public sealed class ConfrontationStageRun : IStageRun, ISaveGuard
    {
        private readonly CaseProgress _progress;
        private StoryScriptRunner _script;
        private Action _afterScript;
        private bool _started;
        private bool _stopped;
        private bool _completed;
        private readonly bool _fresh;

        public ConfrontationStageRun(StageSpec stage, ConfrontationStage data, CaseProgress progress, int position)
        {
            Stage = stage ?? throw new ArgumentNullException(nameof(stage));
            Data = data ?? throw new ArgumentNullException(nameof(data));
            _progress = progress ?? throw new ArgumentNullException(nameof(progress));
            if (position < 0 || position > data.Parts.Count)
            {
                throw new ArgumentOutOfRangeException(nameof(position), position, "position must be 0 or point at one of the parts");
            }

            // 0 は新しく入った印、1 以上は保存から戻した部分の番号 + 1。前の回の減りを残すか満たすかを分けるため。
            _fresh = position == 0;
            PartIndex = _fresh ? 0 : position - 1;
        }

        // 部分に入るたび (始め・次の部分・やり直し) に知らせる。
        public event Action<ConfrontationPart> PartStarted;

        // 揺さぶり・正解・間違いのスクリプトを作り、流し始める前に知らせる。ゲームはここで台詞の表示をつなぐ。
        public event Action<StoryScriptRunner> ScriptStarted;

        public event Action<StoryScriptRunner> ScriptFinished;

        // 正解したとき、正解のスクリプトを流す前に知らせる。
        public event Action<ConfrontationPart> PartCleared;

        // 間違えてゲージを減らした後に知らせる。残りは Gauge で読む。
        public event Action<ConfrontationPart> Missed;

        public event Action GameOver;

        public StageSpec Stage { get; }

        public ConfrontationStage Data { get; }

        public int PartIndex { get; private set; }

        // 部分の番号 + 1 を保存に書く。ゲージの減りとやり直した回数は Data.DamageFlag と Data.RetryFlag のフラグとして事件の保存に載る。
        public int Position => PartIndex + 1;

        public ConfrontationPart Part => Data.Parts[PartIndex];

        public int GaugeMax => Data.GaugeMax;

        public int Retries => Math.Max(0, _progress.Flags.Get(Data.RetryFlag));

        // 今の回で減った量。作り手が保存の後で最大値を変えても、0 と最大値の間に収める。
        public int Damage => Math.Min(Data.GaugeMax, Math.Max(0, _progress.Flags.Get(Data.DamageFlag) - Spent));

        // やり直すまでの回で使い切ったゲージの合計
        private int Spent => Retries * Data.GaugeMax;

        public int Gauge => Data.GaugeMax - Damage;

        public bool IsOver { get; private set; }

        public bool IsPlaying => _started && !_stopped && !_completed;

        // スクリプトの途中ではフラグと証拠品がすでに書き換わり、位置は部分の頭のままなので、流している間は保存を断る。
        public bool CanSave => _script == null;

        // 流しているスクリプト。流していなければ null
        public StoryScriptRunner Script => _script;

        // 今の証言に並ぶ文。フラグで現れる文があるので、揺さぶりのスクリプトを流し終えたら読み直す。推理の部分なら空。
        public IReadOnlyList<StatementSpec> Statements
        {
            get
            {
                var testimony = Part.Testimony;
                if (testimony == null)
                {
                    return Array.Empty<StatementSpec>();
                }

                var shown = new List<StatementSpec>(testimony.Statements.Count);
                foreach (var statement in testimony.Statements)
                {
                    if (IsShown(statement))
                    {
                        shown.Add(statement);
                    }
                }

                return shown.AsReadOnly();
            }
        }

        public void Start()
        {
            if (_started)
            {
                throw new InvalidOperationException("stage '" + Stage.Id + "' has already started");
            }

            if (_stopped)
            {
                throw new InvalidOperationException("stage '" + Stage.Id + "' has been stopped");
            }

            _started = true;
            if (_fresh)
            {
                _progress.Flags.Set(Data.DamageFlag, StoryFlags.DefaultValue);
                _progress.Flags.Set(Data.RetryFlag, StoryFlags.DefaultValue);
            }

            EnterPart();
        }

        public void Halt()
        {
            _stopped = true;
            if (_script != null)
            {
                _script.Finished -= OnScriptFinished;
            }

            _script = null;
            _afterScript = null;
        }

        public ConfrontationRefusal Shake(string statementId)
        {
            var refusal = Ready(ConfrontationPartKind.Testimony);
            if (refusal != ConfrontationRefusal.None)
            {
                return refusal;
            }

            var statement = Shown(statementId);
            if (statement == null)
            {
                return ConfrontationRefusal.UnknownStatement;
            }

            RunScript(statement.ShakeScriptId, null);
            return ConfrontationRefusal.None;
        }

        public ConfrontationRefusal Present(string statementId, string evidenceId)
        {
            var refusal = Ready(ConfrontationPartKind.Testimony);
            if (refusal != ConfrontationRefusal.None)
            {
                return refusal;
            }

            var statement = Shown(statementId);
            if (statement == null)
            {
                return ConfrontationRefusal.UnknownStatement;
            }

            if (!_progress.Evidence.Has(evidenceId))
            {
                return ConfrontationRefusal.NotHeld;
            }

            var testimony = Part.Testimony;
            if (string.Equals(statement.Id, testimony.StatementId, StringComparison.Ordinal)
                && string.Equals(evidenceId, testimony.EvidenceId, StringComparison.Ordinal))
            {
                Clear();
            }
            else
            {
                Miss();
            }

            return ConfrontationRefusal.None;
        }

        // choices は空欄ごとに選んだ候補の番号で、まだ選んでいない空欄は負の数にする。
        public ConfrontationRefusal Deduce(IReadOnlyList<int> choices)
        {
            if (choices == null)
            {
                throw new ArgumentNullException(nameof(choices));
            }

            var refusal = Ready(ConfrontationPartKind.Deduction);
            if (refusal != ConfrontationRefusal.None)
            {
                return refusal;
            }

            var blanks = Part.Deduction.Blanks;
            if (choices.Count != blanks.Count)
            {
                return ConfrontationRefusal.Unfilled;
            }

            foreach (var choice in choices)
            {
                if (choice < 0)
                {
                    return ConfrontationRefusal.Unfilled;
                }
            }

            var correct = true;
            for (var i = 0; i < blanks.Count; i++)
            {
                if (choices[i] >= blanks[i].Candidates.Count)
                {
                    return ConfrontationRefusal.UnknownCandidate;
                }

                correct &= choices[i] == blanks[i].AnswerIndex;
            }

            if (correct)
            {
                Clear();
            }
            else
            {
                Miss();
            }

            return ConfrontationRefusal.None;
        }

        // ゲージを満たして最初の部分に戻す。揺さぶりで立てたフラグ、手に入れた証拠品と Data.DamageFlag は戻さない。
        public ConfrontationRefusal Retry()
        {
            if (!IsPlaying)
            {
                return ConfrontationRefusal.NotPlaying;
            }

            if (!IsOver)
            {
                return ConfrontationRefusal.NotOver;
            }

            // 尽きた回の減りを DamageFlag に残したまま、使い切った分として数え直してゲージを満たす。
            _progress.Flags.Set(Data.DamageFlag, Spent + Data.GaugeMax);
            _progress.Flags.Set(Data.RetryFlag, Retries + 1);
            IsOver = false;
            PartIndex = 0;
            EnterPart();
            return ConfrontationRefusal.None;
        }

        private ConfrontationRefusal Ready(ConfrontationPartKind kind)
        {
            return !IsPlaying ? ConfrontationRefusal.NotPlaying
                : IsOver ? ConfrontationRefusal.Over
                : _script != null ? ConfrontationRefusal.Busy
                : Part.Kind != kind ? ConfrontationRefusal.WrongKind
                : ConfrontationRefusal.None;
        }

        private bool IsShown(StatementSpec statement)
        {
            return _progress.Content.Catalog.Rules.PassesAll(_progress.Flags, statement.Conditions);
        }

        private StatementSpec Shown(string statementId)
        {
            var statement = Part.Testimony.Find(statementId);
            return statement != null && IsShown(statement) ? statement : null;
        }

        private void EnterPart()
        {
            PartStarted?.Invoke(Part);

            // 保存から戻したときにゲージがもう尽きていれば、そのままゲームオーバーの続きから見せる。
            if (IsPlaying && !IsOver && Gauge == 0)
            {
                IsOver = true;
                GameOver?.Invoke();
            }
        }

        private void Clear()
        {
            var part = Part;
            PartCleared?.Invoke(part);
            if (!IsPlaying)
            {
                return;
            }

            if (part.ClearScriptId.Length > 0)
            {
                RunScript(part.ClearScriptId, NextPart);
                return;
            }

            NextPart();
        }

        private void NextPart()
        {
            if (PartIndex + 1 < Data.Parts.Count)
            {
                PartIndex++;
                EnterPart();
                return;
            }

            _completed = true;
            _progress.CompleteStage(this);
        }

        private void Miss()
        {
            var part = Part;
            var damage = Math.Min(Data.GaugeMax, Damage + Data.PenaltyOf(part));
            _progress.Flags.Set(Data.DamageFlag, Spent + damage);
            Missed?.Invoke(part);
            if (!IsPlaying)
            {
                return;
            }

            if (Gauge == 0)
            {
                IsOver = true;
                GameOver?.Invoke();
                return;
            }

            if (part.MissScriptId.Length > 0)
            {
                RunScript(part.MissScriptId, null);
            }
        }

        private void RunScript(string scriptId, Action after)
        {
            // フラグと証拠品は事件全体で 1 つなので、スクリプトにも同じものを渡す。
            var catalog = _progress.Content.Catalog;
            var runner = new StoryScriptRunner(catalog.Scripts.Find(scriptId), _progress.Flags, catalog.Commands, catalog.Rules, _progress.Evidence);
            _script = runner;
            _afterScript = after;
            runner.Finished += OnScriptFinished;
            ScriptStarted?.Invoke(runner);

            // 知らせを受けた側が段階を止めていたら流さない。
            if (ReferenceEquals(_script, runner))
            {
                runner.Start();
            }
        }

        private void OnScriptFinished()
        {
            var runner = _script;
            var after = _afterScript;
            runner.Finished -= OnScriptFinished;
            _script = null;
            _afterScript = null;
            ScriptFinished?.Invoke(runner);
            if (IsPlaying)
            {
                after?.Invoke();
            }
        }
    }
}

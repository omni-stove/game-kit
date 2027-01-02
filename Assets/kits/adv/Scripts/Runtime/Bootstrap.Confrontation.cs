using System;
using System.Collections.Generic;
using Adv.Core;
using GameKit.Core;
using GameKit.Runtime;
using UnityEngine;

namespace Adv.Runtime
{
    public sealed partial class Bootstrap
    {
        private ConfrontationView _confrontationView;
        private bool _confrontationShown;

        // 証言で今見せている文の Id。揺さぶりで文が増えても同じ文を指し続けるよう、番号でなく Id で覚える。
        private string _statementId = string.Empty;

        // 推理の空欄ごとに選んだ候補の番号。まだ選んでいない空欄は -1
        private int[] _deduction = Array.Empty<int>();

        // 正誤のログに出すため、最後に突き付けた物を覚える。
        private string _presentedStatement = string.Empty;
        private string _presentedEvidence = string.Empty;

        // 今の対決の段階。対決でない段階では null
        public ConfrontationStageRun Confrontation { get; private set; }

        // 証言の今見せている文の、ConfrontationStageRun.Statements の中の番号。推理の部分や対決でない段階では -1
        public int StatementIndex
        {
            get
            {
                if (Confrontation == null || Confrontation.Part.Kind != ConfrontationPartKind.Testimony)
                {
                    return -1;
                }

                var statements = Confrontation.Statements;
                for (var i = 0; i < statements.Count; i++)
                {
                    if (string.Equals(statements[i].Id, _statementId, StringComparison.Ordinal))
                    {
                        return i;
                    }
                }

                return statements.Count > 0 ? 0 : -1;
            }
        }

        // 推理で指している行。空欄の数と同じなら答えを出す項目を指している。
        public int SelectedRow { get; private set; }

        // 推理の空欄ごとに選んだ候補の番号。まだ選んでいない空欄は -1
        public IReadOnlyList<int> Deduction => _deduction;

        public ConfrontationView ConfrontationView
        {
            get
            {
                if (_confrontationView == null)
                {
                    _confrontationView = StandIns.CreateOrPrefab<ConfrontationView, StandInConfrontationView>(_confrontationPrefab, transform, "Confrontation (stand-in)");
                    _confrontationView.Hide();
                }

                return _confrontationView;
            }
        }

        private void AttachConfrontation(ConfrontationStageRun run)
        {
            Confrontation = run;
            run.PartStarted += OnPartStarted;
            run.ScriptStarted += OnStageScriptStarted;
            run.ScriptFinished += OnStageScriptFinished;
            run.PartCleared += OnPartCleared;
            run.Missed += OnMissed;
            run.GameOver += OnGameOver;
            _screensDirty = true;
        }

        private void DetachConfrontation(ConfrontationStageRun run)
        {
            run.PartStarted -= OnPartStarted;
            run.ScriptStarted -= OnStageScriptStarted;
            run.ScriptFinished -= OnStageScriptFinished;
            run.PartCleared -= OnPartCleared;
            run.Missed -= OnMissed;
            run.GameOver -= OnGameOver;
            Confrontation = null;
            _statementId = string.Empty;
            _deduction = Array.Empty<int>();
            SelectedRow = 0;
            _screensDirty = true;
        }

        private void ConfrontationCommand(NovelCommand command)
        {
            var run = Confrontation;
            if (!run.IsPlaying)
            {
                return;
            }

            if (run.IsOver)
            {
                if (command == NovelCommand.Advance && run.Retry() == ConfrontationRefusal.None)
                {
                    Cue(SoundKeys.Choose);
                    PlayMusic(MusicCue.Match);
                    Debug.Log(Log.Retried(run.Stage.Id), this);
                }

                return;
            }

            if (command == NovelCommand.Menu)
            {
                OpenMenu(MenuKind.Evidence);
                return;
            }

            if (run.Part.Kind == ConfrontationPartKind.Testimony)
            {
                TestimonyCommand(command);
            }
            else
            {
                DeductionCommand(command);
            }
        }

        private void TestimonyCommand(NovelCommand command)
        {
            switch (command)
            {
                case NovelCommand.Up:
                case NovelCommand.Left:
                    StepStatement(-1);
                    break;
                case NovelCommand.Down:
                case NovelCommand.Right:
                case NovelCommand.Advance:
                    StepStatement(1);
                    break;
                case NovelCommand.Shake:
                    Shake();
                    break;
                case NovelCommand.Present:
                    OpenMenu(MenuKind.Present);
                    break;
            }
        }

        private void DeductionCommand(NovelCommand command)
        {
            var rows = _deduction.Length + 1;
            switch (command)
            {
                case NovelCommand.Up:
                case NovelCommand.Left:
                    SelectedRow = MenuFocus.Move(SelectedRow, -1, rows);
                    Cue(SoundKeys.Cursor);
                    break;
                case NovelCommand.Down:
                case NovelCommand.Right:
                    SelectedRow = MenuFocus.Move(SelectedRow, 1, rows);
                    Cue(SoundKeys.Cursor);
                    break;
                case NovelCommand.Advance:
                    if (SelectedRow < _deduction.Length)
                    {
                        OpenMenu(MenuKind.Candidates, blank: SelectedRow);
                    }
                    else
                    {
                        Deduce();
                    }

                    break;
            }
        }

        // 証言は最後の文の次に最初の文へ戻る。証言を何度も聞き直して矛盾を探すため。
        private void StepStatement(int step)
        {
            var statements = Confrontation.Statements;
            if (statements.Count == 0)
            {
                return;
            }

            _statementId = statements[MenuFocus.Move(StatementIndex, step, statements.Count)].Id;
            Cue(SoundKeys.Advance);
        }

        private void Shake()
        {
            var run = Confrontation;
            var index = StatementIndex;
            if (index < 0 || run.Script != null)
            {
                return;
            }

            var statement = run.Statements[index];
            _statementId = statement.Id;
            Debug.Log(Log.Shook(run.Stage.Id, statement.Id), this);
            run.Shake(statement.Id);
        }

        private void Present(string evidenceId)
        {
            var run = Confrontation;
            var index = StatementIndex;
            if (run == null || index < 0 || run.Script != null || run.IsOver)
            {
                return;
            }

            var statement = run.Statements[index];
            _statementId = statement.Id;
            _presentedStatement = statement.Id;
            _presentedEvidence = evidenceId;

            // Present の中で正誤が知らされることがあるので、正誤の音より先に鳴るよう突き付ける前に鳴らす。
            Cue(SoundKeys.Present, FeedbackKeys.Present);
            run.Present(statement.Id, evidenceId);
        }

        private void Deduce()
        {
            foreach (var choice in _deduction)
            {
                if (choice < 0)
                {
                    // 埋めていない空欄があれば、答えを出さずにその空欄を指す。
                    SelectedRow = Array.IndexOf(_deduction, choice);
                    Cue(SoundKeys.Cursor);
                    return;
                }
            }

            Confrontation.Deduce(_deduction);
        }

        private void OnPartStarted(ConfrontationPart part)
        {
            CloseMenus();
            SelectedRow = 0;
            if (part.Kind == ConfrontationPartKind.Testimony)
            {
                var statements = Confrontation.Statements;
                _statementId = statements.Count > 0 ? statements[0].Id : string.Empty;
                _deduction = Array.Empty<int>();
            }
            else
            {
                _statementId = string.Empty;
                _deduction = new int[part.Deduction.Blanks.Count];
                for (var i = 0; i < _deduction.Length; i++)
                {
                    _deduction[i] = -1;
                }
            }

            _screensDirty = true;
        }

        private void OnPartCleared(ConfrontationPart part)
        {
            LogVerdict(part, true);
            Cue(SoundKeys.Correct, FeedbackKeys.Correct);
            _screensDirty = true;
        }

        private void OnMissed(ConfrontationPart part)
        {
            LogVerdict(part, false);
            Cue(SoundKeys.Wrong, FeedbackKeys.Wrong);
            _screensDirty = true;
        }

        private void OnGameOver()
        {
            CloseMenus();
            PlayMusic(MusicCue.Defeat);
            Debug.Log(Log.GameOver(Confrontation.Stage.Id), this);
            _screensDirty = true;
        }

        private void LogVerdict(ConfrontationPart part, bool correct)
        {
            var run = Confrontation;
            var line = part.Kind == ConfrontationPartKind.Testimony
                ? Log.Presented(run.Stage.Id, _presentedEvidence, _presentedStatement, correct, run.Gauge, run.GaugeMax)
                : Log.Deduced(run.Stage.Id, part.Id, correct, run.Gauge, run.GaugeMax);
            Debug.Log(line, this);
        }

        private void ShowConfrontation()
        {
            if (Confrontation == null)
            {
                if (_confrontationShown && _confrontationView != null)
                {
                    _confrontationView.Hide();
                }

                _confrontationShown = false;
                return;
            }

            ConfrontationView.Show(ConfrontationScreenNow());
            _confrontationShown = true;
        }

        private ConfrontationScreen ConfrontationScreenNow()
        {
            var run = Confrontation;
            var speaker = string.Empty;
            var statement = string.Empty;
            var index = -1;
            var count = 0;
            var blanks = Array.Empty<DeductionRow>();
            if (run.Part.Kind == ConfrontationPartKind.Testimony)
            {
                var statements = run.Statements;
                count = statements.Count;
                index = StatementIndex;
                if (index >= 0)
                {
                    var shown = statements[index];
                    speaker = shown.SpeakerKey.Length > 0 ? _text.Get(shown.SpeakerKey) : string.Empty;
                    statement = _text.Get(shown.LineKey);
                }
            }
            else
            {
                var specs = run.Part.Deduction.Blanks;
                blanks = new DeductionRow[specs.Count];
                for (var i = 0; i < blanks.Length; i++)
                {
                    var spec = specs[i];
                    var choice = i < _deduction.Length ? _deduction[i] : -1;
                    var filled = choice >= 0 && choice < spec.Candidates.Count;
                    blanks[i] = new DeductionRow(
                        spec.PromptKey.Length > 0 ? _text.Get(spec.PromptKey) : string.Empty,
                        filled ? _text.Get(CandidateNameKey(spec.Candidates[choice])) : _text.Get(_keys.Unfilled),
                        filled);
                }
            }

            return new ConfrontationScreen(
                run.Gauge,
                run.GaugeMax,
                Script != null,
                run.IsOver,
                _text.Get(_keys.GameOver),
                speaker,
                statement,
                index,
                count,
                blanks,
                _text.Get(_keys.Submit),
                SelectedRow);
        }

        // 候補は証拠品なら証拠品の名前、人物なら人物の名前、文言ならそのキーで引く。
        private string CandidateNameKey(DeductionCandidate candidate)
        {
            var catalog = Content.Catalog;
            switch (candidate.Kind)
            {
                case DeductionCandidateKind.Evidence:
                    return EvidenceNameKey(candidate.Id);
                case DeductionCandidateKind.Character:
                    var character = catalog.FindCharacter(candidate.Id);
                    return character != null ? character.NameKey : candidate.Id;
                default:
                    return candidate.Id;
            }
        }
    }
}

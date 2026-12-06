using System;
using GameKit.Core;

namespace Adv.Core
{
    // ゲームは StageStarted で Runner の LineShown などを購読し、台詞と選択肢を出す。
    public sealed class NovelStageRun : IStageRun
    {
        private readonly CaseProgress _progress;
        private readonly int _start;
        private bool _started;
        private bool _stopped;

        public NovelStageRun(StageSpec stage, StoryScript script, CaseProgress progress, int position)
        {
            Stage = stage ?? throw new ArgumentNullException(nameof(stage));
            if (script == null)
            {
                throw new ArgumentNullException(nameof(script));
            }

            _progress = progress ?? throw new ArgumentNullException(nameof(progress));
            if (position < 0 || position > script.Commands.Count)
            {
                throw new ArgumentOutOfRangeException(nameof(position), position, "position must be between 0 and the number of commands");
            }

            _start = position;

            // フラグと証拠品は事件全体で 1 つなので、段階ごとに写さず同じものを渡す。
            var catalog = progress.Content.Catalog;
            Runner = new StoryScriptRunner(script, progress.Flags, catalog.Commands, catalog.Rules, progress.Evidence);
        }

        public StageSpec Stage { get; }

        public StoryScriptRunner Runner { get; }

        // 止まっている命令の位置。保存から戻すと、その命令 (台詞・選択肢・待ち) から見せ直す。
        public int Position => Runner.State == StoryRunnerState.NotStarted ? _start : Runner.Index;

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
            Runner.Finished += OnFinished;
            Runner.Start(_start);
        }

        public void Stop()
        {
            _stopped = true;
            Runner.Finished -= OnFinished;
        }

        private void OnFinished()
        {
            Runner.Finished -= OnFinished;
            if (!_stopped)
            {
                _progress.CompleteStage(this);
            }
        }
    }
}

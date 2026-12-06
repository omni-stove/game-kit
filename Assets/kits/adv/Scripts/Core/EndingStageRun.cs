using System;
using GameKit.Core;

namespace Adv.Core
{
    // ゲームは StageStarted で ScriptStarted を購読し、選んだ結末のスクリプトの台詞と選択肢を出す。
    public sealed class EndingStageRun : IStageRun
    {
        private readonly CaseProgress _progress;
        private readonly int _start;
        private bool _started;
        private bool _stopped;

        public EndingStageRun(StageSpec stage, EndingStage data, CaseProgress progress, int position)
        {
            Stage = stage ?? throw new ArgumentNullException(nameof(stage));
            Data = data ?? throw new ArgumentNullException(nameof(data));
            _progress = progress ?? throw new ArgumentNullException(nameof(progress));
            _start = SpecGuard.NonNegative(position, nameof(position));
        }

        // 分かれ道を選んでスクリプトを作り、流し始める前に知らせる。
        public event Action<StoryScriptRunner> ScriptStarted;

        public StageSpec Stage { get; }

        public EndingStage Data { get; }

        // 保存から戻したときもフラグを戻した後で選ぶため、始めるまでは null
        public EndingBranch Branch { get; private set; }

        public StoryScriptRunner Runner { get; private set; }

        public int Position => Runner == null || Runner.State == StoryRunnerState.NotStarted ? _start : Runner.Index;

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

            // 流している途中の保存から戻したときは、条件を見直さずに書いておいた分かれ道を続ける。
            // 結末のスクリプトが条件のフラグを変えても、別の結末の途中へ飛ばないようにするため。
            var index = _start > 0 ? Saved() : -1;
            var start = _start;
            if (index < 0)
            {
                index = Choose();
                start = 0;
            }

            var catalog = _progress.Content.Catalog;
            var branch = Data.Branches[index];
            var script = catalog.Scripts.Find(branch.ScriptId);

            // 保存の後で結末のスクリプトが短くなっていたら、その結末の頭から見せる。
            if (start > script.Commands.Count)
            {
                start = 0;
            }

            _progress.Flags.Set(Data.ResultFlag, index + 1);
            Branch = branch;
            Runner = new StoryScriptRunner(script, _progress.Flags, catalog.Commands, catalog.Rules, _progress.Evidence);
            Runner.Finished += OnFinished;
            ScriptStarted?.Invoke(Runner);
            if (!_stopped)
            {
                Runner.Start(start);
            }
        }

        public void Halt()
        {
            _stopped = true;
            if (Runner != null)
            {
                Runner.Finished -= OnFinished;
            }
        }

        private int Saved()
        {
            var value = _progress.Flags.Get(Data.ResultFlag);
            return value >= 1 && value <= Data.Branches.Count ? value - 1 : -1;
        }

        private int Choose()
        {
            var rules = _progress.Content.Catalog.Rules;
            for (var i = 0; i < Data.Branches.Count; i++)
            {
                if (rules.PassesAll(_progress.Flags, Data.Branches[i].Conditions))
                {
                    return i;
                }
            }

            // EndingStage が最後の分かれ道を条件無しにさせるので、ここへは来ない。
            return Data.Branches.Count - 1;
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

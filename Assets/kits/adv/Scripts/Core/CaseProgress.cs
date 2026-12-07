using System;
using System.Collections.Generic;
using GameKit.Core;

namespace Adv.Core
{
    // 事件の今の章と段階・フラグ・手に入れた証拠品を持ち、段階が終わるたびに次の段階へ進める。
    public sealed class CaseProgress
    {
        // 知らせを受けた側が Start や Restore で別の段階へ移したとき、古い段階の続きの処理を打ち切るために数える。
        private int _moves;

        public CaseProgress(CaseContent content)
        {
            Content = content ?? throw new ArgumentNullException(nameof(content));
            Evidence = new CaseEvidence(content.Catalog);
        }

        // 段階を作り終えて Start を呼ぶ前に知らせる。ゲームはここで段階の表示をつなぐ。
        public event Action<IStageRun> StageStarted;

        public event Action<StageSpec> StageFinished;

        public event Action<ChapterSpec> ChapterFinished;

        public event Action Finished;

        public CaseContent Content { get; }

        // 段階をまたいで 1 つのものを使う。ノベルの段階のスクリプトもこれを読み書きする。
        public StoryFlags Flags { get; } = new StoryFlags();

        public CaseEvidence Evidence { get; }

        public bool IsStarted { get; private set; }

        public bool IsFinished { get; private set; }

        // 始める前と終えた後は null
        public ChapterSpec Chapter { get; private set; }

        // 遊んでいる間は章の中の番号で次の段階へ進めるが、保存には Stage.Id を書く。作り手が段階を書き足しても前の保存を読めるようにするため。
        public int StageIndex { get; private set; }

        public StageSpec Stage => Chapter == null ? null : Chapter.Stages[StageIndex];

        // 段階を終えて次へ移る知らせの最中は null
        public IStageRun Current { get; private set; }

        // chapterId を渡さなければ最初の章から始める。フラグと証拠品はそのまま持ち越すので、新しく遊ぶときは CaseProgress を作り直す。
        public void Start(string chapterId = null)
        {
            ChapterSpec chapter;
            if (chapterId == null)
            {
                chapter = Content.Chapters[0];
            }
            else
            {
                chapter = Content.FindChapter(SpecGuard.ReferenceId(chapterId))
                    ?? throw new ArgumentException("'" + chapterId + "' is not one of the chapters", nameof(chapterId));
            }

            var run = Begin(chapter, 0, 0);
            Leave();
            Enter(chapter, 0, run);
        }

        // 段階が自分を終えたときに呼ぶ。次の段階へ進み、章の最後なら次の章へ、最後の章なら事件を終える。
        public void CompleteStage(IStageRun run)
        {
            if (run == null)
            {
                throw new ArgumentNullException(nameof(run));
            }

            if (!ReferenceEquals(run, Current))
            {
                throw new InvalidOperationException("only the current stage can complete; stage '" + run.Stage?.Id + "' is not being played");
            }

            var chapter = Chapter;
            var stage = Stage;
            var index = StageIndex;
            Current = null;
            var moves = ++_moves;

            StageFinished?.Invoke(stage);
            if (moves != _moves)
            {
                return;
            }

            if (index + 1 < chapter.Stages.Count)
            {
                Enter(chapter, index + 1, Begin(chapter, index + 1, 0));
                return;
            }

            ChapterFinished?.Invoke(chapter);
            if (moves != _moves)
            {
                return;
            }

            var next = Content.IndexOfChapter(chapter.Id) + 1;
            if (next < Content.Chapters.Count)
            {
                var nextChapter = Content.Chapters[next];
                Enter(nextChapter, 0, Begin(nextChapter, 0, 0));
                return;
            }

            Finish();
            Finished?.Invoke();
        }

        public CaseState Save()
        {
            if (!IsStarted)
            {
                throw new InvalidOperationException("the case has not started; there is nothing to save");
            }

            var flags = Flags.ToDictionary();
            if (IsFinished)
            {
                return CaseState.Finished(flags, Evidence.Ids);
            }

            // 段階を移る途中で書くと、終えたはずの段階を最初からやり直す保存になる。
            if (Current == null)
            {
                throw new InvalidOperationException("the case is moving to the next stage; save after StageStarted");
            }

            // 流れているスクリプトがすでに書き換えたフラグと証拠品を保存すると、戻したときに二重に効いたり段階が飛んだりする。
            if (Current is ISaveGuard guard && !guard.CanSave)
            {
                throw new InvalidOperationException("a stage script is running; save after it finishes");
            }

            return new CaseState(Chapter.Id, Current.Stage.Id, Current.Position, flags, Evidence.Ids);
        }

        // 保存が今の事件に合わなければ ArgumentException で断り、今の進み具合を変えない。
        // 終えた事件を戻しても Finished は知らせない。終えた演出を出し直さないため。
        public void Restore(CaseState state)
        {
            var (evidence, chapter, index, run) = Prepare(state);
            Leave();
            Flags.Clear();
            foreach (var pair in state.Flags)
            {
                Flags.Set(pair.Key, pair.Value);
            }

            Evidence.Restore(evidence);
            if (state.IsFinished)
            {
                ++_moves;
                IsStarted = true;
                Finish();
                return;
            }

            Enter(chapter, index, run);
        }

        // Restore と同じ確かめだけをし、合わなければ ArgumentException で断る。段階を始めず、進み具合も知らせも変えない。
        public void Check(CaseState state)
        {
            Prepare(state);
        }

        // 段階の型の Begin は段階を作るだけで始めないので、確かめにも使える。
        private (List<string> Evidence, ChapterSpec Chapter, int Index, IStageRun Run) Prepare(CaseState state)
        {
            if (state == null)
            {
                throw new ArgumentNullException(nameof(state));
            }

            var evidence = Evidence.Checked(state.EvidenceIds, nameof(state));
            if (state.IsFinished)
            {
                return (evidence, null, 0, null);
            }

            var chapter = Content.FindChapter(state.ChapterId)
                ?? throw new ArgumentException("the saved chapter '" + state.ChapterId + "' is not one of the chapters", nameof(state));
            var index = chapter.IndexOf(state.StageId);
            if (index < 0)
            {
                throw new ArgumentException("the saved stage '" + state.StageId + "' is not in chapter '" + chapter.Id + "'", nameof(state));
            }

            return (evidence, chapter, index, Begin(chapter, index, state.Position));
        }

        private IStageRun Begin(ChapterSpec chapter, int index, int position)
        {
            var stage = chapter.Stages[index];
            var type = Content.StageTypes.Find(stage.Type)
                ?? throw new InvalidOperationException("stage '" + stage.Id + "' has the type '" + stage.Type + "', which is not one of the stage types");
            return type.Begin(stage, this, position)
                ?? throw new InvalidOperationException("the stage type '" + type.Id + "' began no run for stage '" + stage.Id + "'");
        }

        private void Leave()
        {
            var current = Current;
            Current = null;
            current?.Halt();
        }

        private void Enter(ChapterSpec chapter, int index, IStageRun run)
        {
            var moves = ++_moves;
            IsStarted = true;
            IsFinished = false;
            Chapter = chapter;
            StageIndex = index;
            Current = run;
            StageStarted?.Invoke(run);

            // 知らせを受けた側がもう別の段階へ移していたら、移した側が止めた段階を始めない。
            if (moves == _moves)
            {
                run.Start();
            }
        }

        private void Finish()
        {
            IsFinished = true;
            Chapter = null;
            StageIndex = 0;
            Current = null;
        }
    }
}

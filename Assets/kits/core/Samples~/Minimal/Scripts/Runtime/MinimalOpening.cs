using System;
using System.Collections.Generic;
using System.IO;
using GameKit.Core;
using GameKit.Runtime;
using UnityEngine;

namespace GameKit.Samples.Minimal
{
    // 試合の前のストーリーの流れを MinimalBootstrap から分けるのは、Awake と Update が走らない Edit Mode のテストで、
    // 台詞と選択肢を進めてストーリーを終えてから試合が始まることを確かめられるようにするため。
    public sealed class MinimalOpening : IDisposable
    {
        public const string LogTag = MinimalTexts.LogTag;

        public const string ScriptId = "minimal.opening";

        // 次に起動したときも既読スキップが効くよう、既読はセーブのフォルダーに残す。
        public const string ReadLogSlot = "story-read-log";

        // スティックの小さな揺れで選んでいる項目が動かないよう、半分より倒したときだけ動かす。
        public const float SelectionThreshold = 0.5f;

        private readonly Action<bool> _startRound;
        private readonly ISaveStorage _storage;
        private bool _listening;
        private bool _watchingReadLog;
        private StoryReadLog _readLog;

        public MinimalOpening(
            StoryScriptRunner runner,
            StoryCutsceneDirector director,
            MessageWindow window,
            CutscenePlayer player,
            CutsceneCatalog cutscenes,
            ISaveStorage storage,
            Action<bool> startRound)
        {
            _startRound = startRound ?? throw new ArgumentNullException(nameof(startRound));
            Runner = runner;
            Director = director;
            Window = window;
            Player = player;
            Cutscenes = cutscenes;
            _storage = storage;
        }

        // 試合の前に流すので時間を止める動きがまだ無く、キットの既定 (止める) にしない。
        public static StoryCutsceneSpec DefaultStoryCutscene { get; } = new StoryCutsceneSpec(timeScaleReason: string.Empty);

        public StoryScriptRunner Runner { get; }

        public StoryCutsceneDirector Director { get; }

        public MessageWindow Window { get; }

        public CutscenePlayer Player { get; }

        public CutsceneCatalog Cutscenes { get; }

        public MinimalOpeningStage Stage { get; private set; } = MinimalOpeningStage.Waiting;

        public bool IsWaiting => Stage == MinimalOpeningStage.Waiting;

        public bool IsPlaying => Stage == MinimalOpeningStage.Playing;

        public bool IsDone => Stage == MinimalOpeningStage.Done;

        // 最後まで流したか。流せずに試合を始めたときは false。
        public bool Completed { get; private set; }

        public bool LocksInput => IsPlaying && Director.LocksInput;

        public bool IsChoosing => IsPlaying && Runner.State == StoryRunnerState.Choice;

        public IReadOnlyList<StoryOption> Options => IsChoosing ? Runner.Options : Array.Empty<StoryOption>();

        // Options の中の番号。
        public int Selected { get; private set; }

        public static StoryCommandSet Commands(CutsceneCatalog cutscenes)
        {
            if (cutscenes == null)
            {
                throw new ArgumentNullException(nameof(cutscenes));
            }

            var commands = StoryCommandSet.Default;
            foreach (var type in StoryCutsceneCommands.Types(cutscenes.Find))
            {
                commands = commands.With(type);
            }

            return commands;
        }

        public static StoryScriptRunner CreateRunner(StoryScript script, CutsceneCatalog cutscenes)
        {
            return new StoryScriptRunner(script, new StoryFlags(), Commands(cutscenes));
        }

        // 倒したままの間に毎フレーム動かないよう、倒し始めたフレームだけ 1 つ動かす。
        public static int SelectionStep(float previousY, float y)
        {
            if (y >= SelectionThreshold && previousY < SelectionThreshold)
            {
                return -1;
            }

            if (y <= -SelectionThreshold && previousY > -SelectionThreshold)
            {
                return 1;
            }

            return 0;
        }

        // 流せる物が欠けていれば試合を止めたままにしないよう、その場で試合を始めて false を返す。
        public bool Begin()
        {
            if (!IsWaiting)
            {
                throw new InvalidOperationException("the opening has already begun");
            }

            if (Runner == null || Director == null || Window == null || Player == null || Cutscenes == null)
            {
                Finish(false);
                return false;
            }

            LoadReadLog();
            Listen(true);
            Stage = MinimalOpeningStage.Playing;
            Window.Bind(Runner);
            Director.Bind(Runner, Player, Window, Cutscenes);
            Debug.Log($"{LogTag} the opening story '{Runner.Script.Id}' starts; {Window.ReadLog.Count} command(s) already read");
            Runner.Start();
            return true;
        }

        // 送りと選択肢の決定は同じ押下なので、1 つの所で読み、選んだフレームに台詞まで送らないようにする。
        public void Handle(MinimalStoryInput input)
        {
            if (!IsPlaying)
            {
                return;
            }

            if (input.ToggleAuto)
            {
                Window.Auto = !Window.Auto;
                Debug.Log($"{LogTag} story auto={Window.Auto}");
            }

            if (input.ToggleSkipRead)
            {
                SetSkip(Window.Skip == MessageSkipMode.ReadOnly ? MessageSkipMode.Off : MessageSkipMode.ReadOnly);
            }

            if (input.ToggleSkipAll)
            {
                SetSkip(Window.Skip == MessageSkipMode.All ? MessageSkipMode.Off : MessageSkipMode.All);
            }

            if (IsChoosing)
            {
                if (input.Step != 0)
                {
                    MoveSelection(input.Step);
                }

                if (input.Advance)
                {
                    Choose(Selected);
                }

                return;
            }

            if (input.Advance)
            {
                Window.Press();
            }
        }

        public void MoveSelection(int step)
        {
            var count = Options.Count;
            if (count == 0 || step == 0)
            {
                return;
            }

            Selected = (((Selected + step) % count) + count) % count;
        }

        public StoryRefusal Choose(int index)
        {
            if (!IsPlaying)
            {
                return IsDone ? StoryRefusal.Finished : StoryRefusal.NotStarted;
            }

            var option = index >= 0 && index < Runner.Options.Count ? Runner.Options[index] : null;
            var refusal = Runner.Choose(index);
            if (refusal == StoryRefusal.None)
            {
                Debug.Log($"{LogTag} chose '{option?.LineKey}' in '{Runner.Script.Id}'");
            }

            return refusal;
        }

        public void Dispose()
        {
            Listen(false);
            WatchReadLog(false);
        }

        private void SetSkip(MessageSkipMode skip)
        {
            Window.Skip = skip;
            Debug.Log($"{LogTag} story skip={Window.Skip}");
        }

        private void Listen(bool listen)
        {
            if (listen == _listening || Runner == null)
            {
                return;
            }

            _listening = listen;
            if (listen)
            {
                Runner.ChoicesShown += OnChoicesShown;
                Runner.Finished += OnFinished;
            }
            else
            {
                Runner.ChoicesShown -= OnChoicesShown;
                Runner.Finished -= OnFinished;
            }
        }

        private void OnChoicesShown(IReadOnlyList<StoryOption> options)
        {
            Selected = 0;
        }

        private void OnFinished()
        {
            if (!IsPlaying || !Runner.IsFinished)
            {
                return;
            }

            Listen(false);

            // 外すとカメラを戻し、イベントスキップの入力も手放す。どちらの部品も、配り始めた後の Finished は外した後なら何もしない。
            if (Director != null)
            {
                Director.Unbind();
            }

            if (Window != null)
            {
                Window.Unbind();
            }

            Finish(true);
        }

        private void Finish(bool completed)
        {
            Stage = MinimalOpeningStage.Done;
            Completed = completed;
            _startRound(completed);
        }

        // 壊れた記録で遊べなくならないよう、読めなければ既読無しから始め、次に読んだときに書き直す。
        private void LoadReadLog()
        {
            if (_storage == null)
            {
                return;
            }

            string text;
            try
            {
                if (!_storage.TryRead(ReadLogSlot, out text))
                {
                    text = null;
                }
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                Debug.LogWarning($"{LogTag} the read lines could not be loaded from '{ReadLogSlot}': {e.Message}; starting with nothing read");
                text = null;
            }

            if (text != null)
            {
                try
                {
                    Window.ReadLog.Restore(StoryReadLog.FromJson(text));
                }
                catch (FormatException e)
                {
                    Debug.LogWarning($"{LogTag} the read lines in '{ReadLogSlot}' are broken: {e.Message}; starting with nothing read");
                }
            }

            WatchReadLog(true);
        }

        private void WatchReadLog(bool watch)
        {
            if (watch == _watchingReadLog)
            {
                return;
            }

            _watchingReadLog = watch;
            if (watch)
            {
                _readLog = Window.ReadLog;
                _readLog.Changed += SaveReadLog;
            }
            else
            {
                _readLog.Changed -= SaveReadLog;
                _readLog = null;
            }
        }

        // 途中で抜けても読んだ所までを残すよう、読むたびに書く。
        private void SaveReadLog()
        {
            try
            {
                _storage.Write(ReadLogSlot, _readLog.ToJson());
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                // 書けなくてもストーリーは続けられるので、止めずにログに残す。次に読んだときに書き直す。
                Debug.LogError($"{LogTag} the read lines could not be saved to '{ReadLogSlot}': {e.Message}");
            }
        }
    }

    public enum MinimalOpeningStage
    {
        Waiting,
        Playing,
        Done,
    }

    public readonly struct MinimalStoryInput
    {
        public static readonly MinimalStoryInput None = default;

        public MinimalStoryInput(bool advance, bool toggleAuto, bool toggleSkipRead, bool toggleSkipAll, int step)
        {
            Advance = advance;
            ToggleAuto = toggleAuto;
            ToggleSkipRead = toggleSkipRead;
            ToggleSkipAll = toggleSkipAll;
            Step = Math.Sign(step);
        }

        public bool Advance { get; }

        public bool ToggleAuto { get; }

        public bool ToggleSkipRead { get; }

        public bool ToggleSkipAll { get; }

        public int Step { get; }
    }
}

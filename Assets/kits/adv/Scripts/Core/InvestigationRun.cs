using System;
using System.Collections.Generic;
using System.Globalization;
using GameKit.Core;

namespace Adv.Core
{
    // ゲームは ScriptStarted で Runner の LineShown などを購読し、調べたときと話を聞いたときの台詞を出す。
    // 調べた回数と聞いた回数は事件のフラグに置くので、CaseProgress の保存にそのまま載る。保存の位置は今いる場所の番号。
    // スクリプトの途中ではフラグと証拠品がすでに書き換わっているので、流している間は保存を断る (CanSave)。回数はスクリプトを流し終えてから数える。
    public sealed class InvestigationRun : IStageRun, ISaveGuard
    {
        private readonly CaseProgress _progress;
        private int _place;
        private bool _started;
        private bool _stopped;
        private bool _completed;
        private string _countFlag;

        public InvestigationRun(StageSpec stage, InvestigationStage data, CaseProgress progress, int position)
        {
            Stage = stage ?? throw new ArgumentNullException(nameof(stage));
            Data = data ?? throw new ArgumentNullException(nameof(data));
            _progress = progress ?? throw new ArgumentNullException(nameof(progress));
            if (position < 0 || position >= data.Places.Count)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(position), position, "stage '" + stage.Id + "' position must point at one of its " + data.Places.Count.ToString(CultureInfo.InvariantCulture) + " places");
            }

            _place = position;
            FlagPrefix = data.FlagPrefixFor(ChapterIdOf(progress.Content, stage), stage);
        }

        // 作ったスクリプトを流し始める前に知らせる。ゲームはここで台詞の表示をつなぐ。
        public event Action<StoryScriptRunner> ScriptStarted;

        public event Action<StoryScriptRunner> ScriptFinished;

        public event Action<InvestigationPlace> Moved;

        public StageSpec Stage { get; }

        public InvestigationStage Data { get; }

        public string FlagPrefix { get; }

        public int Position => _place;

        public InvestigationPlace Place => Data.Places[_place];

        // 流れているスクリプト。流れていなければ null
        public StoryScriptRunner Runner { get; private set; }

        public bool IsPlaying => _started && !_stopped && !_completed;

        public bool IsBusy => Runner != null;

        public bool CanSave => !IsBusy;

        // 今のフラグで移れる場所。今いる場所も含め、書いた順に並べる。
        public IReadOnlyList<InvestigationPlace> OpenPlaces
        {
            get
            {
                var list = new List<InvestigationPlace>();
                for (var i = 0; i < Data.Places.Count; i++)
                {
                    if (i == _place || Passes(Data.Places[i].Conditions))
                    {
                        list.Add(Data.Places[i]);
                    }
                }

                return list.AsReadOnly();
            }
        }

        // 今の場所で今のフラグで調べられる所
        public IReadOnlyList<InvestigationSpot> Spots => Visible(Place.Spots, s => s.Conditions);

        // 今の場所に今のフラグでいる人物
        public IReadOnlyList<InvestigationPerson> People => Visible(Place.People, p => p.Conditions);

        // 足りない証拠品。終える条件を見せるために、必要な順に並べる。
        public IReadOnlyList<string> MissingEvidence
        {
            get
            {
                var list = new List<string>();
                foreach (var id in Data.RequiredEvidence)
                {
                    if (!_progress.Evidence.Has(id))
                    {
                        list.Add(id);
                    }
                }

                return list.AsReadOnly();
            }
        }

        public bool CanComplete => MissingEvidence.Count == 0 && Passes(Data.RequiredFlags);

        // 今の場所にいないか条件を満たさない人物には、空を返す。
        public IReadOnlyList<InvestigationTopic> TopicsOf(string characterId)
        {
            var person = FindPerson(characterId);
            return person == null ? Array.Empty<InvestigationTopic>() : Visible(person.Topics, t => t.Conditions);
        }

        public int TimesExamined(string spotId)
        {
            return _progress.Flags.Get(InvestigationStage.ExaminedFlag(FlagPrefix, Place.PlaceId, spotId));
        }

        public int TimesHeard(string characterId, string topicId)
        {
            return _progress.Flags.Get(InvestigationStage.HeardFlag(FlagPrefix, characterId, topicId));
        }

        public bool HasHeard(string characterId, string topicId)
        {
            return TimesHeard(characterId, topicId) > 0;
        }

        // 証拠品の一覧に出す名前のキー。今のフラグで書き換えがあればそれを使う。
        public string NameKeyOf(string evidenceId)
        {
            var spec = KnownEvidence(evidenceId);
            var key = spec.NameKey;
            foreach (var revision in Data.EvidenceRevisions)
            {
                if (revision.NameKey.Length > 0 && string.Equals(revision.EvidenceId, spec.Id, StringComparison.Ordinal) && Passes(revision.Conditions))
                {
                    key = revision.NameKey;
                }
            }

            return key;
        }

        // 空なら説明を出さない。
        public string DescriptionKeyOf(string evidenceId)
        {
            var spec = KnownEvidence(evidenceId);
            var key = spec.DescriptionKey;
            foreach (var revision in Data.EvidenceRevisions)
            {
                if (revision.DescriptionKey.Length > 0 && string.Equals(revision.EvidenceId, spec.Id, StringComparison.Ordinal) && Passes(revision.Conditions))
                {
                    key = revision.DescriptionKey;
                }
            }

            return key;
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

            // 保存から戻したときや前の段階で条件がそろっていたときは、調べることが無いのでそのまま次へ進む。
            CompleteIfReady();
        }

        public void Halt()
        {
            _stopped = true;
            var runner = Runner;
            Runner = null;
            if (runner != null)
            {
                runner.Finished -= OnScriptFinished;
            }
        }

        public InvestigationRefusal MoveTo(string placeId)
        {
            var refusal = Idle();
            if (refusal != InvestigationRefusal.None)
            {
                return refusal;
            }

            var index = Data.IndexOfPlace(placeId);
            if (index < 0)
            {
                return InvestigationRefusal.UnknownPlace;
            }

            if (index == _place)
            {
                return InvestigationRefusal.AlreadyThere;
            }

            if (!Passes(Data.Places[index].Conditions))
            {
                return InvestigationRefusal.Closed;
            }

            _place = index;
            Moved?.Invoke(Place);
            return InvestigationRefusal.None;
        }

        public InvestigationRefusal Examine(string spotId)
        {
            var refusal = Idle();
            if (refusal != InvestigationRefusal.None)
            {
                return refusal;
            }

            var spot = Place.FindSpot(spotId);
            if (spot == null || !Passes(spot.Conditions))
            {
                return InvestigationRefusal.UnknownSpot;
            }

            var flag = InvestigationStage.ExaminedFlag(FlagPrefix, Place.PlaceId, spot.Id);
            Run(spot.ScriptFor(_progress.Flags.Get(flag)), flag);
            return InvestigationRefusal.None;
        }

        // 重なった所では後に書いたもの (上に描くもの) を調べる。
        public InvestigationRefusal ExamineAt(float x, float y)
        {
            var refusal = Idle();
            if (refusal != InvestigationRefusal.None)
            {
                return refusal;
            }

            var spots = Spots;
            for (var i = spots.Count - 1; i >= 0; i--)
            {
                if (spots[i].Area.Contains(x, y))
                {
                    return Examine(spots[i].Id);
                }
            }

            return InvestigationRefusal.NothingThere;
        }

        public InvestigationRefusal Ask(string characterId, string topicId)
        {
            var refusal = Idle();
            if (refusal != InvestigationRefusal.None)
            {
                return refusal;
            }

            var person = FindPerson(characterId);
            if (person == null)
            {
                return InvestigationRefusal.Absent;
            }

            var topic = person.FindTopic(topicId);
            if (topic == null || !Passes(topic.Conditions))
            {
                return InvestigationRefusal.UnknownTopic;
            }

            var flag = InvestigationStage.HeardFlag(FlagPrefix, person.CharacterId, topic.Id);
            Run(topic.ScriptFor(_progress.Flags.Get(flag)), flag);
            return InvestigationRefusal.None;
        }

        // スクリプトの外 (証拠品の画面など) でフラグや証拠品を変えたときに、ゲームが呼んで終える条件を確かめる。
        // 終えて次の段階へ進んだら true を返す。
        public bool CompleteIfReady()
        {
            if (!IsPlaying || IsBusy || !CanComplete)
            {
                return false;
            }

            _completed = true;
            _progress.CompleteStage(this);
            return true;
        }

        // 段階を作る時点では CaseProgress.Chapter が前の章のままのことがあるので、段階そのものから章を探す。
        private static string ChapterIdOf(CaseContent content, StageSpec stage)
        {
            foreach (var chapter in content.Chapters)
            {
                foreach (var candidate in chapter.Stages)
                {
                    if (ReferenceEquals(candidate, stage))
                    {
                        return chapter.Id;
                    }
                }
            }

            throw new ArgumentException("stage '" + stage.Id + "' is not in any chapter", nameof(stage));
        }

        private InvestigationRefusal Idle()
        {
            if (!IsPlaying)
            {
                return InvestigationRefusal.NotPlaying;
            }

            return IsBusy ? InvestigationRefusal.Busy : InvestigationRefusal.None;
        }

        private void Run(string scriptId, string countFlag)
        {
            var catalog = _progress.Content.Catalog;

            // フラグと証拠品は事件全体で 1 つなので、ノベルの段階と同じものを渡す。
            var runner = new StoryScriptRunner(catalog.Scripts.Find(scriptId), _progress.Flags, catalog.Commands, catalog.Rules, _progress.Evidence);
            Runner = runner;
            _countFlag = countFlag;
            runner.Finished += OnScriptFinished;
            ScriptStarted?.Invoke(runner);

            // 知らせを受けた側が段階を止めていたら流さない。
            if (ReferenceEquals(Runner, runner))
            {
                runner.Start();
            }
        }

        private void OnScriptFinished()
        {
            var runner = Runner;
            if (runner == null)
            {
                return;
            }

            runner.Finished -= OnScriptFinished;
            Runner = null;
            var count = _progress.Flags.Get(_countFlag);
            if (count < int.MaxValue)
            {
                _progress.Flags.Set(_countFlag, count + 1);
            }

            ScriptFinished?.Invoke(runner);
            CompleteIfReady();
        }

        private InvestigationPerson FindPerson(string characterId)
        {
            var person = Place.FindPerson(characterId);
            return person != null && Passes(person.Conditions) ? person : null;
        }

        private EvidenceSpec KnownEvidence(string evidenceId)
        {
            return _progress.Content.Catalog.FindEvidence(evidenceId)
                ?? throw new ArgumentException("'" + evidenceId + "' is not one of the evidence", nameof(evidenceId));
        }

        private bool Passes(IReadOnlyList<StoryFlagCondition> conditions)
        {
            return _progress.Content.Catalog.Rules.PassesAll(_progress.Flags, conditions);
        }

        private System.Collections.ObjectModel.ReadOnlyCollection<T> Visible<T>(IReadOnlyList<T> items, Func<T, IReadOnlyList<StoryFlagCondition>> conditionsOf)
        {
            var list = new List<T>();
            foreach (var item in items)
            {
                if (Passes(conditionsOf(item)))
                {
                    list.Add(item);
                }
            }

            return list.AsReadOnly();
        }
    }
}

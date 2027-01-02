using System;
using System.Collections.Generic;
using GameKit.Core;
using GameKit.Navigation;
using GameKit.Runtime;
using Rts.Core;
using UnityEngine;
using MapPoint = System.Numerics.Vector2;

namespace Rts.Runtime
{
    // core の声の入力 (VoiceCommandInput) を、試合ごとの声の命令 (VoiceCommander) と画面 (Bootstrap) につなぐ。
    // 押して話す案内と話している間の印、認識した文と決まった命令か断った訳を声の欄に出し、命令を受けた物と行き先を点滅させ、返事を字幕と声で流す。
    // 声の命令は Bootstrap を書き換えずに足せるよう、Bootstrap の GameStarted・Stepped と Selection の知らせだけで動く。
    [DisallowMultipleComponent]
    public sealed class VoiceControl : MonoBehaviour
    {
        public const string StandInViewName = "VoiceView (stand-in)";
        public const string RepliesAudioName = "VoiceReplies";

        // 声の欄の文言キーの前置き。キットの文言の表 (strings.json) のキーにそろえる。命令の後ろには命令の Id、断った訳の後ろには VoiceOrderRefusals.KeyOf を付ける。
        public const string HudKeyPrefix = "rts.voice.hud.";
        public const float DefaultFlashSeconds = 1.2f;
        public const float DefaultBlinkSeconds = 0.15f;

        private static readonly IReadOnlyList<KeyValuePair<string, string>> _noStrings = Array.Empty<KeyValuePair<string, string>>();

        [SerializeField, Tooltip("声で動かす画面。空なら同じ GameObject から、無ければシーンから探す")]
        private Bootstrap _bootstrap;

        [SerializeField, Tooltip("マイクと認識器をつなぐ core の部品。空なら同じ GameObject から探し、無ければ付ける")]
        private VoiceCommandInput _input;

        [SerializeField, Tooltip("班・言い回し・読みの JSON。空なら Resources/Rts/voice から読む")]
        private AssetOverride<TextAsset> _voice;

        [SerializeField, Tooltip("声の欄の Prefab (VoiceView を持つ)。空ならキットの仮の欄を OnGUI で描く")]
        private AssetOverride<VoiceView> _viewPrefab;

        [SerializeField, Tooltip("命令を受けた物と行き先に出す輪。横 (x・z) を 1 にした物。空なら仮の板を作る")]
        private AssetOverride<GameObject> _flashRing;

        [SerializeField]
        private VoiceHudKeys _keys = new VoiceHudKeys(HudKeyPrefix);

        // 型を替えても欄の名前を変えないのは、シーンに保存した返事の声を外さないため。
        [SerializeField, Tooltip("返事の文言キー (rts.voice.reply.accepted など) と話し手の文言キー (班の nameKey など) ごとの声の素材。無い返事は字幕だけを出す")]
        private List<SpeechClip> _replyClips = new List<SpeechClip>();

        [SerializeField, Tooltip("命令を受けた物と行き先を点滅させる秒")]
        private float _flashSeconds = DefaultFlashSeconds;

        [SerializeField, Tooltip("点滅の点く・消えるそれぞれの秒。0 なら点けたままにする")]
        private float _blinkSeconds = DefaultBlinkSeconds;

        [SerializeField, Tooltip("試合の始めに、自分のユニットを種類ごとに班へ分けるか")]
        private bool _fillSquadsAtStart = true;

        [SerializeField, Tooltip("返事の字幕 (SpeechFeed) を声の欄に出すか。ゲームが自分の字幕で出すなら外す")]
        private bool _showSubtitles = true;

        [SerializeField, Tooltip("作ったユニットを、同じ種類のユニットのいる班 (いなければ空の班) に入れるか。入れないと、作ったユニットは声では全軍でしか動かせない")]
        private bool _enlistProduced = true;

        private RtsVoiceSpec _spec;
        private Content _specContent;
        private GameLanguage? _language;
        private VoiceView _view;
        private VoiceFlash _flash;
        private AudioSource _audio;
        private Selection _selection;
        private VoiceListening _listening;
        private VoiceCaptureMode? _hintMode;
        private bool _attached;
        private bool _filling;
        private bool _candidatesStale;

        public Bootstrap Bootstrap => _bootstrap;

        public VoiceCommandInput VoiceInput => _input;

        public RtsVoiceSpec Spec => _spec;

        // 今の試合の声の命令。声の JSON に遊ぶ言語の文法が無ければ null で、マウスだけで遊ぶ。
        public VoiceCommander Commander { get; private set; }

        public SquadGroups Groups { get; private set; }

        public VoiceHudKeys Keys => _keys;

        public VoiceListening Listening => _listening;

        public VoiceView View
        {
            get
            {
                if (_view == null)
                {
                    _view = _viewPrefab.Instantiate(transform, CreateStandIn);
                }

                return _view;
            }
        }

        public VoiceFlash Flash => _flash ??= new VoiceFlash(
            _flashRing.Asset, _bootstrap != null ? _bootstrap.Look.Material.Asset : null, _bootstrap != null ? _bootstrap.Look.Colors : null);

        public static RtsVoiceSpec ReadSpec(TextAsset asset, Content content)
        {
            _ = content ?? throw new ArgumentNullException(nameof(content));
            var problems = new List<string>();
            var spec = RtsVoiceJson.Read(
                KitDataPaths.Source(asset, KitDataPaths.PathIn(ResourcePaths.Folder, RtsVoiceJson.ResourceName)), content, problems);
            foreach (var problem in problems)
            {
                Debug.LogError(problem);
            }

            return spec;
        }

        // Awake を通さずにつなぐ。EditMode では Awake も OnEnable も呼ばれないので、テストはここから始める。
        // input を渡さなければマイクを使わず、Handle に渡した結果だけで動く。
        public void Begin(Bootstrap bootstrap, RtsVoiceSpec spec, GameLanguage language, VoiceCommandInput input = null)
        {
            Detach();
            _bootstrap = bootstrap != null ? bootstrap : throw new ArgumentNullException(nameof(bootstrap));
            _spec = spec ?? throw new ArgumentNullException(nameof(spec));
            _specContent = bootstrap.Content;
            _language = language;
            _input = input;
            Attach();
        }

        // つないだ知らせを外し、点滅を消す。EditMode では OnDisable が呼ばれないので、テストはここで終える。
        public void End()
        {
            Detach();
            _flash?.Dispose();
            _flash = null;
            Commander = null;
            Groups = null;
        }

        // 聞き取った 1 つの結果を試合の命令にし、声の欄・点滅・返事に出す。命令まで届かなければ null。
        // マイクを通さずに文を流すときと、テストもここを呼ぶ。
        public VoiceOrderResult Handle(VoiceCommandOutcome outcome, string heard, VoiceMatch match)
        {
            if (Commander == null || outcome == VoiceCommandOutcome.Cancelled)
            {
                return null;
            }

            // 止めている間に命令を入れると、閉じたときに見ていない所で試合が動き出すため。
            if (_bootstrap.IsPaused)
            {
                Debug.Log($"{Log.Tag} voice heard '{heard}' while paused; not ordered");
                return null;
            }

            heard ??= string.Empty;
            var text = Text;
            VoiceOrderResult order = null;
            string line;
            bool refused;
            if (Commander.Game.Ended)
            {
                line = VoiceOrderLine.NotHeard(VoiceHeard.MatchEndedKey, _keys, text);
                refused = true;
            }
            else if ((outcome == VoiceCommandOutcome.Accepted || outcome == VoiceCommandOutcome.Refused) && match != null)
            {
                order = Commander.Execute(match);
                refused = !order.IsAccepted;
                line = refused ? VoiceOrderLine.Refused(order.Refusal, _keys, text) : VoiceOrderLine.Accepted(Commander, match, order, _keys, text);
                if (!refused)
                {
                    FlashOrder(order);
                }
            }
            else
            {
                line = VoiceOrderLine.NotHeard(VoiceCommandOutcomes.KeyOf(outcome), _keys, text);
                refused = true;
            }

            Debug.Log($"{Log.Tag} voice heard '{heard}': {VoiceCommandOutcomes.KeyOf(outcome)}, {(order == null ? "no order" : order.IntentId + " " + VoiceOrderRefusals.KeyOf(order.Refusal))}");
            View.ShowResult(heard, line, refused);
            SayReplies();
            return order;
        }

        // 文を照らしてから Handle に渡す。認識器を通さずに確かめるのに使う。
        public VoiceOrderResult Hear(string heard)
        {
            if (Commander == null)
            {
                return null;
            }

            var match = Commander.Match(heard ?? string.Empty);
            return Handle(match.IsAccepted ? VoiceCommandOutcome.Accepted : VoiceCommandOutcome.Refused, heard, match);
        }

        // 1 フレーム分を進める。EditMode のテストからも Play と同じ手順で進めるため、経過秒を受ける。
        public void Tick(float deltaSeconds)
        {
            if (Commander == null || _bootstrap == null || _bootstrap.Match == null)
            {
                return;
            }

            if (Groups.Sync(Commander.Game))
            {
                NoteSelection();
            }

            var listening = ListeningNow();
            if (listening != _listening)
            {
                _listening = listening;
                View.ShowListening(listening);
            }

            // 照らすのは話し終えた後なので、刻みで変わった見えている敵は、話している間だけ登録し直す。
            if (_candidatesStale && listening != VoiceListening.Idle)
            {
                RefreshCandidates();
            }

            if (_input != null && _input.Settings.Mode != _hintMode)
            {
                ShowHint();
            }

            Flash.Step(deltaSeconds, _bootstrap.Match, _bootstrap.PlayerFactionId, _bootstrap.Minimap);
        }

        private TextLookup Text => _bootstrap != null ? _bootstrap.Text : new TextLookup(null);

        private void Awake()
        {
            if (_bootstrap == null)
            {
                _bootstrap = GetComponent<Bootstrap>();
            }

            if (_bootstrap == null)
            {
                _bootstrap = FindAnyObjectByType<Bootstrap>();
            }

            if (_input == null)
            {
                _input = GetComponent<VoiceCommandInput>();
            }

            if (_input == null)
            {
                _input = gameObject.AddComponent<VoiceCommandInput>();
            }
        }

        private void OnEnable()
        {
            if (_bootstrap == null)
            {
                Debug.LogError($"{Log.Tag} no {nameof(Bootstrap)} is in the scene; voice orders are off");
                return;
            }

            Attach();
        }

        private void OnDisable()
        {
            Detach();
        }

        private void OnDestroy()
        {
            End();
        }

        private void Update()
        {
            Tick(Time.unscaledDeltaTime);
        }

        private void Attach()
        {
            if (_attached)
            {
                return;
            }

            _attached = true;
            _bootstrap.GameStarted += OnGameStarted;
            _bootstrap.Stepped += OnStepped;
            if (_input != null)
            {
                _input.Processed += OnProcessed;
                _input.CaptureStarted += OnCaptureStarted;
            }

            if (_showSubtitles)
            {
                SpeechFeed.Spoken += OnSpoken;
            }

            // Bootstrap の Awake が先に試合を作っていれば、GameStarted はもう過ぎているので、ここで始める。
            if (_bootstrap.Match != null)
            {
                OnGameStarted(_bootstrap.Match);
            }
        }

        private void Detach()
        {
            if (!_attached)
            {
                return;
            }

            _attached = false;
            if (_bootstrap != null)
            {
                _bootstrap.GameStarted -= OnGameStarted;
                _bootstrap.Stepped -= OnStepped;
            }

            if (_input != null)
            {
                _input.Processed -= OnProcessed;
                _input.CaptureStarted -= OnCaptureStarted;
            }

            SpeechFeed.Spoken -= OnSpoken;
            WatchSelection(null);
        }

        private void OnGameStarted(StandardMatch match)
        {
            Commander = null;
            Groups = null;
            _flash?.Clear();
            WatchSelection(null);

            var spec = SpecFor(_bootstrap.Content);
            var language = ChooseLanguage(spec);
            if (language == null)
            {
                ShowHint();
                return;
            }

            Commander = new VoiceCommander(match.Game, _bootstrap.PlayerFactionId, spec, language.Language, null, match.Battle, match.Economy);
            Groups = new SquadGroups(Commander.Squads, _bootstrap.Selection);
            if (_fillSquadsAtStart)
            {
                _filling = true;
                try
                {
                    Groups.FillByType(match.Game, _bootstrap.PlayerFactionId);
                }
                finally
                {
                    _filling = false;
                }
            }

            WatchSelection(_bootstrap.Selection);
            RefreshCandidates();
            if (_input != null)
            {
                _input.UseGrammar(Commander.Language.Grammar);
                _input.Candidates = Commander.Candidates;
            }

            _listening = VoiceListening.Idle;
            View.ShowListening(_listening);
            ShowHint();
            Debug.Log($"{Log.Tag} voice orders on for '{_bootstrap.PlayerFactionId}' in '{language.Language.Code}' with {Commander.Squads.Specs.Count} squads and {match.Game.Map.Landmarks.Count} landmarks");
        }

        private void OnStepped(StandardMatch match)
        {
            if (Commander == null || match.Game != Commander.Game)
            {
                return;
            }

            Commander.Update();
            if (_enlistProduced)
            {
                Enlist(match);
            }

            SayReplies();
            _candidatesStale = true;
        }

        // その刻みに作った自分のユニットを班に入れる。Stepped は刻みごとに呼ばれるので、その刻みの知らせだけを読む。
        private void Enlist(StandardMatch match)
        {
            var game = match.Game;

            // 同じ刻みの Ctrl+数字 の組み直しを、足す前に班へ写す。後だと _seen が新しい組で上書きされ、写されない。
            Groups.Sync(game);

            // 班の組に覚えさせるために選び直すので、その間の選択の知らせで「さっきの班」を変えない。
            _filling = true;
            try
            {
                foreach (var e in match.Economy.Events)
                {
                    if (e.Kind == EconomyEventKind.Produced && e.Tick == game.Tick && e.FactionId == _bootstrap.PlayerFactionId)
                    {
                        Groups.Enlist(game, e.EntityId);
                    }
                }
            }
            finally
            {
                _filling = false;
            }
        }

        private void OnProcessed(VoiceCommandResult result)
        {
            Handle(result.Outcome, result.Text, result.Match);
        }

        // 区切りを拾い始めたら、照らす前に今の試合の候補にしておく。
        private void OnCaptureStarted()
        {
            if (Commander != null)
            {
                RefreshCandidates();
            }
        }

        private void OnSpoken(SubtitleSpeech speech)
        {
            View.ShowReply(speech.Speaker, speech.Text);
        }

        // マウスや数字で班か建物を選んだら、「さっきの班」「そこで」が指す物にする。
        private void OnSelectionChanged()
        {
            if (!_filling)
            {
                NoteSelection();
            }
        }

        private void NoteSelection()
        {
            if (Commander == null || _selection == null)
            {
                return;
            }

            if (_selection.BuildingId != 0)
            {
                Commander.NoteBuilding(_selection.BuildingId);
                return;
            }

            var squadId = Groups.SelectedSquad(Commander.Game);
            if (squadId != null)
            {
                Commander.NoteSquad(squadId);
            }
        }

        private void WatchSelection(Selection selection)
        {
            if (_selection != null)
            {
                _selection.Changed -= OnSelectionChanged;
            }

            _selection = selection;
            if (_selection != null)
            {
                _selection.Changed += OnSelectionChanged;
            }
        }

        private void RefreshCandidates()
        {
            Commander.RefreshCandidates();
            _candidatesStale = false;
        }

        private VoiceListening ListeningNow()
        {
            return _input != null ? _input.Listening : VoiceListening.Idle;
        }

        private void ShowHint()
        {
            if (Commander == null || _input == null)
            {
                _hintMode = _input != null ? _input.Settings.Mode : (VoiceCaptureMode?)null;
                View.ShowHint(string.Empty);
                return;
            }

            var settings = _input.Settings;
            _hintMode = settings.Mode;
            if (!settings.PushToTalk)
            {
                View.ShowHint(Text.Get(_keys.OpenMic));
                return;
            }

            View.ShowHint(Text.Format(_keys.PushToTalk, _input.PushToTalkKeyText));
        }

        private void SayReplies()
        {
            if (Commander == null || Commander.Replies.Count == 0)
            {
                return;
            }

            var source = _bootstrap.Text.Source?.Invoke() ?? new StringTable(_noStrings);
            foreach (var reply in Commander.TakeReplies())
            {
                VoiceReplySpeech.Say(reply, source);
                var clip = SpeechClip.Find(_replyClips, reply.SpeakerKey, reply.TextKey);
                if (clip != null)
                {
                    // 前の返事の声を止めて今の返事を鳴らす。返事が重なると、どの班の声か聞き分けられないため。
                    var audio = EnsureAudio();
                    LendToDucker(audio);
                    audio.clip = clip;
                    audio.Play();
                }
            }
        }

        private void FlashOrder(VoiceOrderResult order)
        {
            if (_bootstrap.Stage == null)
            {
                return;
            }

            var game = Commander.Game;
            var ids = new List<int>();
            MapPoint? target = null;
            foreach (var command in order.Commands)
            {
                foreach (var id in command.UnitIds)
                {
                    if (!ids.Contains(id))
                    {
                        ids.Add(id);
                    }
                }

                target ??= PointOf(game, command.Order.Target);
            }

            if (order.BuildingId != 0)
            {
                ids.Add(order.BuildingId);
            }

            Flash.Begin(_bootstrap.Stage, game, ids, target, _flashSeconds, _blinkSeconds);
        }

        private static MapPoint? PointOf(Game game, OrderTarget target)
        {
            switch (target.Kind)
            {
                case OrderTargetKind.Point:
                    return target.Point;
                case OrderTargetKind.Entity when game.TryFindUnit(target.EntityId, out var unit):
                    return unit.Position;
                case OrderTargetKind.Entity when game.TryFindBuilding(target.EntityId, out var building):
                    return building.Center;
                case OrderTargetKind.Entity when game.TryFindSite(target.EntityId, out var site):
                    return site.Cell.Center;
                default:
                    return null;
            }
        }

        private RtsVoiceSpec SpecFor(Content content)
        {
            if (_spec != null && (_specContent == null || ReferenceEquals(_specContent, content)))
            {
                return _spec;
            }

            var asset = _voice.Resolve(() =>
            {
                var own = _bootstrap.Data[ResourcePaths.VoiceFile];
                return own != null ? own : Resources.Load<TextAsset>(KitDataPaths.PathIn(ResourcePaths.Folder, RtsVoiceJson.ResourceName));
            });
            _spec = ReadSpec(asset, content);
            _specContent = content;
            return _spec;
        }

        // 遊ぶ言語の文法が無ければ声の命令を切る。別の言語の文法で照らすと、話した言葉がまず合わないため。
        private RtsVoiceLanguage ChooseLanguage(RtsVoiceSpec spec)
        {
            if (spec.Languages.Count == 0)
            {
                Debug.Log($"{Log.Tag} the voice data has no languages; voice orders are off");
                return null;
            }

            var language = _language ?? (_input != null ? _input.Language : spec.Languages[0].Language);
            var found = spec.FindLanguage(language);
            if (found == null)
            {
                Debug.LogError($"{Log.Tag} the voice data has no grammar for '{language.Code}'; voice orders are off");
            }

            return found;
        }

        // 声が無い返事は、KitHost のダッカーが文の長さから見積もって BGM を下げる。声があればその長さだけ下げるよう、声の音源を渡す。
        private void LendToDucker(AudioSource audio)
        {
            var host = _bootstrap != null ? _bootstrap.Host : null;
            var ducker = host != null ? host.SpeechDucker : null;
            if (ducker == null || Array.IndexOf(ducker.VoiceSources, audio) >= 0)
            {
                return;
            }

            var sources = new AudioSource[ducker.VoiceSources.Length + 1];
            ducker.VoiceSources.CopyTo(sources, 0);
            sources[sources.Length - 1] = audio;
            ducker.VoiceSources = sources;
        }

        private AudioSource EnsureAudio()
        {
            if (_audio != null)
            {
                return _audio;
            }

            var host = new GameObject(RepliesAudioName);
            host.transform.SetParent(transform, false);
            _audio = host.AddComponent<AudioSource>();
            _audio.playOnAwake = false;
            _audio.spatialBlend = 0f;
            return _audio;
        }

        private VoiceView CreateStandIn()
        {
            var host = new GameObject(StandInViewName);
            host.transform.SetParent(transform, false);
            return host.AddComponent<StandInVoiceView>();
        }
    }
}

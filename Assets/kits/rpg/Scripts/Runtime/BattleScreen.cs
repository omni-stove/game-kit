using System;
using System.Collections.Generic;
using GameKit.Core;
using GameKit.Runtime;
using Rpg.Core;
using UnityEngine;

namespace Rpg.Runtime
{
    // 戦闘のモード (BattleMode) が始めた戦闘を見せ、仲間の指示を受けて 1 ラウンドずつ進める。フィールドの画面とは別の部品にし、どの画面の組み方からでも同じ Begin で差し込めるようにする。
    // 敵の姿は BattleStage に、HP・指示の一覧・出来事の文は差し替えできる BattleView に出す。文はキーで引き、戦闘の進行 (Rpg.Core) には表示の文と UI の型を持たせない。
    [DisallowMultipleComponent]
    public sealed partial class BattleScreen : MonoBehaviour
    {
        [SerializeField]
        private BattleLook _look = new BattleLook();

        [SerializeField]
        private ScreenSounds _sounds = new ScreenSounds();

        [SerializeField]
        private ScreenKeys _keys = new ScreenKeys();

        [SerializeField, Tooltip("戦闘の画面の部品の Prefab (BattleView を持つ)。空ならキットの仮の部品を OnGUI で描く")]
        private AssetOverride<BattleView> _viewPrefab;

        [SerializeField, Tooltip("敵を映すカメラ。空なら Main Camera を使い、それも無ければ作る")]
        private Camera _camera;

        private AudioSource _audio;
        private AudioSource _music;
        private BattleView _view;
        private BattleStage _stage;
        private TextLookup _text = new TextLookup(null);

        // 戦闘の画面に渡す物が変わったか。Tick の終わりに 1 度だけ渡し直す。
        private bool _dirty;

        public event Action<Battle> Closed;

        public Game Game { get; private set; }

        public BattleMode Mode { get; private set; }

        // 見せている戦闘。戦闘をしていなければ null
        public Battle Battle { get; private set; }

        public BattlePhase Phase { get; private set; }

        public BattleLook Look => _look;

        public ScreenSounds Sounds => _sounds;

        public ScreenKeys Keys => _keys;

        public TextLookup Text => _text;

        public Camera Camera => _camera;

        public BattleStage Stage => _stage;

        // 今見せている出来事か決着の文
        public string Message { get; private set; } = string.Empty;

        public BattleView View
        {
            get
            {
                if (_view == null)
                {
                    _view = _viewPrefab.Instantiate(transform, () => CreateStandIn<StandInBattleView>("Battle (stand-in)"));
                    _view.Hide();
                }

                return _view;
            }
        }

        public void Use(TextLookup text)
        {
            _text = text ?? throw new ArgumentNullException(nameof(text));
            _dirty = true;
            ShowView();
        }

        public void Use(ScreenKeys keys)
        {
            _keys = keys ?? throw new ArgumentNullException(nameof(keys));
            _dirty = true;
            ShowView();
        }

        public void Use(BattleLook look)
        {
            _look = look ?? throw new ArgumentNullException(nameof(look));
            if (_stage != null)
            {
                _stage.Use(look);
            }
        }

        public void Use(Camera camera)
        {
            _camera = camera;
        }

        // モードが戦闘を始めたら見せ、終えたら隠す。Begin の時点で戦闘の途中なら、その戦闘から見せる。
        public void Begin(Game game, BattleMode mode)
        {
            if (game == null)
            {
                throw new ArgumentNullException(nameof(game));
            }

            if (mode == null)
            {
                throw new ArgumentNullException(nameof(mode));
            }

            End();
            Game = game;
            Mode = mode;
            EnsureAudio();
            EnsureCamera();
            EnsureStage();
            mode.Started += OnStarted;
            mode.Finished += OnFinished;
            if (mode.Current != null)
            {
                Attach(mode.Current);
            }
        }

        // 今のモードから外れ、見せている戦闘を隠す。モードの戦闘そのものは終えない。
        public void End()
        {
            if (Mode != null)
            {
                Mode.Started -= OnStarted;
                Mode.Finished -= OnFinished;
            }

            Detach();
            Mode = null;
            Game = null;
        }

        // 1 フレーム分を進める。入力機器を読まずに操作と経過秒を受けるのは、EditMode のテストからも Play と同じ手順で進めるため。
        public void Tick(ScreenCommand? command, float deltaSeconds)
        {
            if (float.IsNaN(deltaSeconds) || float.IsInfinity(deltaSeconds) || deltaSeconds < 0f)
            {
                throw new ArgumentOutOfRangeException(nameof(deltaSeconds), deltaSeconds, "deltaSeconds must be finite and not negative");
            }

            if (Battle == null)
            {
                return;
            }

            if (command.HasValue)
            {
                Command(command.Value);
                _dirty = true;
            }

            if (Battle != null && Phase == BattlePhase.Playing)
            {
                Play(deltaSeconds);
            }

            AgePopups(deltaSeconds);
            if (_stage != null)
            {
                _stage.Animate(deltaSeconds);
            }

            ShowView();
        }

        private void Command(ScreenCommand command)
        {
            switch (Phase)
            {
                case BattlePhase.Command:
                case BattlePhase.Use:
                case BattlePhase.Target:
                    ChooseCommand(command);
                    break;
                case BattlePhase.Playing:
                    if (command == ScreenCommand.Confirm)
                    {
                        SkipEvent();
                    }

                    break;
                case BattlePhase.Result:
                    if (command == ScreenCommand.Confirm)
                    {
                        Close();
                    }

                    break;
            }
        }

        // 決着を見せ終えたら、フィールドへ戻して画面を閉じる。
        private void Close()
        {
            var battle = Battle;
            ScreenSounds.Play(_audio, _sounds.Confirm);
            if (Game.Modes.Current == ModeKind.Battle)
            {
                Game.EndBattle();
            }

            // モードを差し込まずに戦闘を見せていたときは Finished が来ないので、ここで外す。
            if (ReferenceEquals(Battle, battle))
            {
                Detach();
            }

            Closed?.Invoke(battle);
        }

        private void OnStarted(Battle battle)
        {
            Attach(battle);
        }

        private void OnFinished(Battle battle)
        {
            if (ReferenceEquals(Battle, battle))
            {
                Detach();
            }
        }

        private void Attach(Battle battle)
        {
            Detach();
            Battle = battle;
            battle.Happened += OnHappened;
            battle.Ended += OnEnded;
            Debug.Log(Log.BattleStarted(battle.Troop.Id, battle.TroopBattlers.Count, battle.Seed), this);
            EnsureStage();
            _stage.Aim(_camera);
            _stage.Show(battle.TroopBattlers);
            ScreenSounds.Loop(_music, _sounds.BattleMusic);
            ResetPlayback();
            Message = _text.Format(_keys.Appeared, _text.Get(NameKeyOr(battle.Troop.NameKey, battle.Troop.Id)));
            NextChooser();
            _dirty = true;
            ShowView();
        }

        private void Detach()
        {
            var battle = Battle;
            if (battle == null)
            {
                return;
            }

            battle.Happened -= OnHappened;
            battle.Ended -= OnEnded;
            Battle = null;
            Phase = BattlePhase.Idle;
            Message = string.Empty;
            ClearChoosing();
            ResetPlayback();
            if (_stage != null)
            {
                _stage.Clear();
            }

            if (_music != null)
            {
                _music.Stop();
            }

            if (_view != null)
            {
                _view.Hide();
            }
        }

        private void OnHappened(BattleEvent happened)
        {
            if (happened.Kind == BattleEventKind.LeveledUp)
            {
                Debug.Log(Log.LeveledUp(happened.TargetId, happened.Amount), this);
            }
        }

        private void OnEnded(BattleOutcome outcome)
        {
            Debug.Log(Log.BattleEnded(Battle.Troop.Id, outcome, Battle.Round), this);
        }

        private void ShowView()
        {
            if (!_dirty && _popups.Count == 0)
            {
                return;
            }

            _dirty = false;
            if (Battle == null)
            {
                return;
            }

            View.Show(StateNow());
        }

        private BattleScreenState StateNow()
        {
            var party = new List<BattlerRow>(Battle.PartyBattlers.Count);
            foreach (var battler in Battle.PartyBattlers)
            {
                party.Add(RowOf(battler, null));
            }

            var enemies = new List<BattlerRow>(Battle.TroopBattlers.Count);
            foreach (var battler in Battle.TroopBattlers)
            {
                enemies.Add(RowOf(battler, ViewportOf(battler.Id)));
            }

            var popups = new List<DamagePopup>(_popups.Count);
            foreach (var popup in _popups)
            {
                popups.Add(new DamagePopup(popup.BattlerId, popup.Amount, popup.Heal, popup.Critical, popup.Age));
            }

            var choosing = Phase == BattlePhase.Command || Phase == BattlePhase.Use || Phase == BattlePhase.Target;
            return new BattleScreenState(
                Phase,
                Message,
                party,
                enemies,
                choosing ? NameOf(ActingId) : string.Empty,
                choosing ? _rows : null,
                choosing ? Selected : -1,
                popups);
        }

        private BattlerRow RowOf(Battler battler, Vector2? viewport)
        {
            var acting = Phase == BattlePhase.Playing ? battler.Id == _shownActorId : battler.Id == ActingId;
            var targeted = Phase == BattlePhase.Target ? battler.Id == SelectedId : Phase == BattlePhase.Playing && battler.Id == _shownTargetId;
            return new BattlerRow(
                battler.Id, NameOf(battler.Id), battler.Hp, battler.MaxHp, battler.Mp, battler.MaxMp, battler.IsDown, acting, targeted, viewport);
        }

        private Vector2? ViewportOf(string battlerId)
        {
            if (_camera == null || _stage == null || _stage.IsGone(battlerId))
            {
                return null;
            }

            var top = _stage.TopOf(battlerId);
            if (!top.HasValue)
            {
                return null;
            }

            var point = _camera.WorldToViewportPoint(top.Value);
            return point.z <= 0f ? (Vector2?)null : new Vector2(point.x, point.y);
        }

        private string NameOf(string battlerId)
        {
            if (string.IsNullOrEmpty(battlerId) || Battle == null)
            {
                return string.Empty;
            }

            var battler = Battle.Find(battlerId);
            if (battler == null)
            {
                return battlerId;
            }

            return battler.Member != null
                ? _text.Get(NameKeyOr(battler.Member.Spec.NameKey, battler.Member.Id))
                : _text.Get(NameKeyOr(battler.Enemy.NameKey, battler.Enemy.Id));
        }

        // スキル・道具・装備・状態異常の名前を Id で引く。どれでもない Id (属性など) はそのまま返す。
        private string UseNameOf(string id)
        {
            if (string.IsNullOrEmpty(id))
            {
                return string.Empty;
            }

            var content = Game.Content;
            var key = content.FindSkill(id)?.NameKey ?? content.FindItem(id)?.NameKey ?? content.FindGear(id)?.NameKey
                ?? Battle.Spec.FindStatus(id)?.NameKey;
            return _text.Get(NameKeyOr(key, id));
        }

        private static string NameKeyOr(string nameKey, string id)
        {
            return string.IsNullOrEmpty(nameKey) ? id : nameKey;
        }

        private void OnDestroy()
        {
            End();
        }

        private void EnsureStage()
        {
            if (_stage == null)
            {
                _stage = BattleStage.Create(transform, _look);
                return;
            }

            _stage.Use(_look);
        }

        private void EnsureCamera()
        {
            if (_camera != null)
            {
                return;
            }

            _camera = Camera.main;
            if (_camera == null)
            {
                _camera = new GameObject("Camera").AddComponent<Camera>();
                _camera.gameObject.AddComponent<AudioListener>();
            }
        }

        // 効果音と BGM を分けるのは、BGM の止めや差し替えで鳴っている効果音を切らないため。
        private void EnsureAudio()
        {
            if (_audio == null)
            {
                _audio = ScreenSounds.NewSource(gameObject);
            }

            if (_music == null)
            {
                _music = ScreenSounds.NewSource(gameObject);
            }
        }

        private T CreateStandIn<T>(string name)
            where T : Component
        {
            var standIn = new GameObject(name);
            standIn.transform.SetParent(transform, false);
            return standIn.AddComponent<T>();
        }

        private static int Wrap(int index, int count)
        {
            return count <= 0 ? -1 : ((index % count) + count) % count;
        }
    }
}

using System;
using System.Collections.Generic;
using GameKit.Core;
using GameKit.Runtime;
using Rpg.Core;
using UnityEngine;

namespace Rpg.Runtime
{
    // フィールドを通らずに戦闘とメニューの画面を Play で試す部品。空のシーンに置くと Resources/Rpg の内容で戦闘を始め、
    // 勝つか逃げたら店のメニューを、全滅したら宿のメニューを開き、メニューを閉じると次の群れと戦う。
    [DisallowMultipleComponent]
    public sealed class ScreenTrial : MonoBehaviour
    {
        public const int DefaultSeed = 1;
        public const string DefaultShopId = "village-shop";
        public const string DefaultInnId = "village-inn";

        public static readonly IReadOnlyList<string> DefaultTroopIds = new[] { "slimes", "slime-and-bat" };

        [SerializeField, Tooltip("順に戦う群れの Id (troops.json)。最後まで戦ったら最初へ戻る")]
        private List<string> _troopIds = new List<string>(DefaultTroopIds);

        [SerializeField, Tooltip("戦闘の後に開く店の Id (menu.json)。空なら店でなくふつうのメニューを開く")]
        private string _shopId = DefaultShopId;

        [SerializeField, Tooltip("全滅した後に開く宿の Id (menu.json)")]
        private string _innId = DefaultInnId;

        [SerializeField, Tooltip("戦闘の乱数の種。同じ種と同じ指示なら同じ流れになる")]
        private int _seed = DefaultSeed;

        [SerializeField, Tooltip("入力の定義 (Input Actions の JSON)。空なら Resources/Rpg/screen-input を読む")]
        private AssetOverride<TextAsset> _input;

        [SerializeField]
        private BattleScreen _battle;

        [SerializeField]
        private MenuScreen _menu;

        public Game Game { get; private set; }

        public BattleMode BattleMode { get; private set; }

        public MenuMode MenuMode { get; private set; }

        public ScreenControls Controls { get; private set; }

        public BattleScreen Battle => _battle;

        public MenuScreen Menu => _menu;

        // 戦い終えた数。次に戦う群れを決めるのに使う。
        public int Battles { get; private set; }

        public IReadOnlyList<string> TroopIds => _troopIds;

        public string NextTroopId => _troopIds == null || _troopIds.Count == 0 ? string.Empty : _troopIds[Battles % _troopIds.Count] ?? string.Empty;

        // Awake を通さずに内容を渡して始める。EditMode では Awake が呼ばれないので、テストはここから始める。
        public void Begin(Content content, MenuSpec menu, BattleSpec battle = null)
        {
            if (content == null)
            {
                throw new ArgumentNullException(nameof(content));
            }

            if (menu == null)
            {
                throw new ArgumentNullException(nameof(menu));
            }

            Release();
            Game = new Game(content);
            BattleMode = new BattleMode(battle ?? content.BattleSpec, _seed);
            MenuMode = new MenuMode(Game, menu);
            Game.Modes.Register(BattleMode);
            Game.Modes.Register(MenuMode);
            EnsureScreens();
            _battle.Begin(Game, BattleMode);
            _menu.Begin(Game, MenuMode);
            _battle.Closed += OnBattleClosed;
            _menu.Closed += OnMenuClosed;
            Battles = 0;
            StartNextBattle();
        }

        // 1 フレーム分を進める。今のモードの画面にだけ操作を渡す。
        public void Tick(ScreenCommand? command, float deltaSeconds)
        {
            if (Game == null)
            {
                throw new InvalidOperationException("Begin with the content before ticking");
            }

            Game.Tick(deltaSeconds);
            var current = Game.Modes.Current;
            _battle.Tick(current == ModeKind.Battle ? command : null, deltaSeconds);
            _menu.Tick(current == ModeKind.Menu ? command : null, deltaSeconds);
        }

        public ModeSwitchResult StartNextBattle()
        {
            var troopId = NextTroopId;
            if (Game.Content.FindTroop(troopId) == null)
            {
                Debug.LogWarning(Log.TroopMissing(troopId), this);
                return ModeSwitchResult.UnknownTroop;
            }

            var result = Game.StartBattle(troopId);
            if (result == ModeSwitchResult.Switched)
            {
                return result;
            }

            Debug.Log(Log.BattleRefused(troopId, result), this);

            // 全員が倒れていると戦闘を始められないので、宿で立て直させる。
            if (result == ModeSwitchResult.NotAllowed && Game.Modes.Current == ModeKind.Field && !RestartIfBroke())
            {
                MenuMode.OpenInn(_innId);
            }

            return result;
        }

        // 宿代を払えない全滅は、宿でも店でも立て直せず抜けられなくなる。試遊なので Game を作り直して最初から始める。
        private bool RestartIfBroke()
        {
            var inn = MenuMode.Spec.FindInn(_innId);
            if (inn == null || Game.Money >= inn.Price)
            {
                return false;
            }

            var content = Game.Content;
            var menu = MenuMode.Spec;
            var battle = BattleMode.Spec;
            Begin(content, menu, battle);
            return true;
        }

        private void Awake()
        {
            Content content;
            MenuSpec menu;
            try
            {
                content = ScreenResources.LoadContent();
                menu = ScreenResources.LoadMenu(content);
            }
            catch (Exception e) when (e is TuningJsonException || e is ArgumentException)
            {
                Debug.LogError(Log.ContentRejected(e.Message), this);
                enabled = false;
                return;
            }

            var input = _input.IsSet ? _input.Asset : ScreenResources.LoadInput();
            if (input == null)
            {
                Debug.LogError(KitLog.InputMissing(Log.Tag, ScreenResources.InputPath), this);
                enabled = false;
                return;
            }

            try
            {
                Controls = ScreenControls.Load(input.text);
            }
            catch (Exception e) when (e is FormatException || e is ArgumentException)
            {
                Debug.LogError(KitLog.InputRejected(Log.Tag, input.name, e.Message), this);
                enabled = false;
                return;
            }

            Begin(content, menu);
        }

        private void OnEnable()
        {
            Controls?.Enable();
        }

        private void OnDisable()
        {
            Controls?.Disable();
        }

        private void OnDestroy()
        {
            Release();
            Controls?.Dispose();
            Controls = null;
        }

        private void Update()
        {
            if (Game == null || Controls == null)
            {
                return;
            }

            Tick(Controls.Read(), Time.deltaTime);
        }

        private void OnBattleClosed(Battle battle)
        {
            Battles++;
            if (Game.Modes.Current != ModeKind.Field)
            {
                return;
            }

            var wiped = true;
            foreach (var member in Game.Party.Members)
            {
                wiped &= member.IsDown;
            }

            if (wiped && RestartIfBroke())
            {
                return;
            }

            var opened = wiped
                ? MenuMode.OpenInn(_innId)
                : string.IsNullOrEmpty(_shopId) ? MenuMode.Open() : MenuMode.OpenShop(_shopId);
            if (opened != MenuOpenResult.Opened)
            {
                StartNextBattle();
            }
        }

        private void OnMenuClosed()
        {
            if (Game.Modes.Current == ModeKind.Field)
            {
                StartNextBattle();
            }
        }

        private void Release()
        {
            if (_battle != null)
            {
                _battle.Closed -= OnBattleClosed;
                _battle.End();
            }

            if (_menu != null)
            {
                _menu.Closed -= OnMenuClosed;
                _menu.End();
            }

            Game = null;
            BattleMode = null;
            MenuMode = null;
        }

        private void EnsureScreens()
        {
            if (_battle == null)
            {
                _battle = GetComponentInChildren<BattleScreen>();
            }

            if (_battle == null)
            {
                _battle = NewChild<BattleScreen>("BattleScreen");
            }

            if (_menu == null)
            {
                _menu = GetComponentInChildren<MenuScreen>();
            }

            if (_menu == null)
            {
                _menu = NewChild<MenuScreen>("MenuScreen");
            }
        }

        private T NewChild<T>(string name)
            where T : Component
        {
            var holder = new GameObject(name);
            holder.transform.SetParent(transform, false);
            return holder.AddComponent<T>();
        }
    }
}

using System;
using System.Collections.Generic;
using System.Globalization;
using GameKit.Core;
using GameKit.Runtime;
using Rpg.Core;
using UnityEngine;

namespace Rpg.Runtime
{
    // メニューのモード (MenuMode) が開いている間、仲間のステータス・装備の付け替え・道具・店・宿の画面を見せて操作を渡す。フィールドの画面とは別の部品にし、どの画面の組み方からでも同じ Begin で差し込めるようにする。
    // 一覧とステータスは差し替えできる MenuView に出す。文はキーで引き、メニューの進行 (Rpg.Core) には表示の文と UI の型を持たせない。
    [DisallowMultipleComponent]
    public sealed partial class MenuScreen : MonoBehaviour
    {
        [SerializeField]
        private ScreenSounds _sounds = new ScreenSounds();

        [SerializeField]
        private ScreenKeys _keys = new ScreenKeys();

        [SerializeField, Tooltip("メニューの画面の部品の Prefab (MenuView を持つ)。空ならキットの仮の部品を OnGUI で描く")]
        private AssetOverride<MenuView> _viewPrefab;

        private readonly List<ScreenRow> _rows = new List<ScreenRow>();
        private readonly List<string> _rowIds = new List<string>();
        private AudioSource _audio;
        private MenuView _view;
        private TextLookup _text = new TextLookup(null);
        private bool _dirty;

        public event Action Closed;

        public Game Game { get; private set; }

        public MenuMode Mode { get; private set; }

        public MenuPage Page { get; private set; }

        public int Selected { get; private set; }

        // 見ている仲間の Party.Members の中の番号
        public int MemberIndex { get; private set; }

        // 装備の候補を選んでいるスロット
        public string SlotId { get; private set; } = string.Empty;

        // 使う相手を選んでいる道具
        public string ItemId { get; private set; } = string.Empty;

        // 最後の操作の結果の文
        public string Message { get; private set; } = string.Empty;

        public ScreenSounds Sounds => _sounds;

        public ScreenKeys Keys => _keys;

        public TextLookup Text => _text;

        // 一覧の行ごとの Id。項目の種類・仲間・スロット・品の Id のどれか。装備の候補の「外す」は空
        public IReadOnlyList<string> RowIds => _rowIds;

        public IReadOnlyList<ScreenRow> Rows => _rows;

        public string SelectedId => Selected >= 0 && Selected < _rowIds.Count ? _rowIds[Selected] : string.Empty;

        public PartyMember Member
        {
            get
            {
                var members = Game?.Party.Members;
                return members == null || members.Count == 0 ? null : members[Mathf.Clamp(MemberIndex, 0, members.Count - 1)];
            }
        }

        public MenuView View
        {
            get
            {
                if (_view == null)
                {
                    _view = _viewPrefab.Instantiate(transform, () => CreateStandIn<StandInMenuView>("Menu (stand-in)"));
                    _view.Hide();
                }

                return _view;
            }
        }

        public void Use(TextLookup text)
        {
            _text = text ?? throw new ArgumentNullException(nameof(text));
            Rebuild();
        }

        public void Use(ScreenKeys keys)
        {
            _keys = keys ?? throw new ArgumentNullException(nameof(keys));
            Rebuild();
        }

        // メニューが開いたら見せ、閉じたら隠す。Begin の時点で開いていれば、そこから見せる。
        public void Begin(Game game, MenuMode mode)
        {
            if (game == null)
            {
                throw new ArgumentNullException(nameof(game));
            }

            if (mode == null)
            {
                throw new ArgumentNullException(nameof(mode));
            }

            if (!ReferenceEquals(mode.Game, game))
            {
                throw new ArgumentException("the menu belongs to another game", nameof(mode));
            }

            End();
            Game = game;
            Mode = mode;
            EnsureAudio();
            game.Modes.Changed += OnModeChanged;
            mode.FacilityChanged += OnFacilityChanged;
            if (mode.IsOpen)
            {
                Opened();
            }
        }

        // 今のモードから外れ、画面を隠す。メニューのモードそのものは閉じない。
        public void End()
        {
            if (Game != null)
            {
                Game.Modes.Changed -= OnModeChanged;
            }

            if (Mode != null)
            {
                Mode.FacilityChanged -= OnFacilityChanged;
            }

            Hide();
            Game = null;
            Mode = null;
        }

        // 1 フレーム分を進める。入力機器を読まずに操作を受けるのは、EditMode のテストからも Play と同じ手順で進めるため。
        public void Tick(ScreenCommand? command, float deltaSeconds)
        {
            if (float.IsNaN(deltaSeconds) || float.IsInfinity(deltaSeconds) || deltaSeconds < 0f)
            {
                throw new ArgumentOutOfRangeException(nameof(deltaSeconds), deltaSeconds, "deltaSeconds must be finite and not negative");
            }

            if (Page == MenuPage.Closed)
            {
                return;
            }

            if (command.HasValue)
            {
                Command(command.Value);
                _dirty = true;
            }

            ShowView();
        }

        private void Command(ScreenCommand command)
        {
            switch (command)
            {
                case ScreenCommand.Up:
                    Move(-1);
                    break;
                case ScreenCommand.Down:
                    Move(1);
                    break;
                case ScreenCommand.Left:
                    StepMember(-1);
                    break;
                case ScreenCommand.Right:
                    StepMember(1);
                    break;
                case ScreenCommand.Confirm:
                    Confirm();
                    break;
                case ScreenCommand.Cancel:
                    Back();
                    break;
            }
        }

        // 端で止めずに反対の端へ回す。一覧が短いので、戻るより回る方が早いため。
        private void Move(int step)
        {
            if (_rows.Count == 0)
            {
                return;
            }

            Selected = Wrap(Selected + step, _rows.Count);
            if (Page == MenuPage.Status)
            {
                MemberIndex = Selected;
            }

            ScreenSounds.Play(_audio, _sounds.Cursor);
        }

        // ステータス・装備・店の品揃えでは、左右で見ている仲間を替える。
        private void StepMember(int step)
        {
            if (Page != MenuPage.Status && Page != MenuPage.Gear && Page != MenuPage.GearPick && Page != MenuPage.Buy)
            {
                return;
            }

            var count = Game.Party.Members.Count;
            if (count <= 1)
            {
                return;
            }

            MemberIndex = Wrap(MemberIndex + step, count);
            ScreenSounds.Play(_audio, _sounds.Cursor);
            if (Page == MenuPage.Status)
            {
                Go(MenuPage.Status, MemberIndex);
            }
            else
            {
                Go(Page, Selected);
            }
        }

        private void CloseMenu()
        {
            ScreenSounds.Play(_audio, _sounds.Cancel);
            if (Mode.Close() != ModeSwitchResult.Switched)
            {
                // モードの切り替えが断られても画面だけは閉じ、操作を受けられないまま開いて見えることを避ける。
                Hide();
                Closed?.Invoke();
            }
        }

        private void OnModeChanged(ModeKind from, ModeKind to)
        {
            if (to == ModeKind.Menu && Mode.IsOpen)
            {
                Opened();
            }
            else if (from == ModeKind.Menu && Page != MenuPage.Closed)
            {
                Hide();
                Debug.Log(Log.MenuClosed(), this);
                Closed?.Invoke();
            }
        }

        // 開いている間に店や宿が替わったら、その画面へ移る。開くとき・閉じるときの知らせは OnModeChanged が受け持つ。
        private void OnFacilityChanged()
        {
            if (Page == MenuPage.Closed || !Mode.IsOpen || (Mode.Shop == null && Mode.Inn == null))
            {
                return;
            }

            Go(Mode.Shop != null ? MenuPage.Shop : MenuPage.Inn, 0);
        }

        private void Opened()
        {
            MemberIndex = 0;
            Message = string.Empty;
            Debug.Log(Log.MenuOpened(Mode.Shop?.Id ?? string.Empty, Mode.Inn?.Id ?? string.Empty), this);
            Go(Mode.Shop != null ? MenuPage.Shop : Mode.Inn != null ? MenuPage.Inn : MenuPage.Top, 0);
        }

        private void Hide()
        {
            Page = MenuPage.Closed;
            Selected = 0;
            SlotId = string.Empty;
            ItemId = string.Empty;
            Message = string.Empty;
            _rows.Clear();
            _rowIds.Clear();
            if (_view != null)
            {
                _view.Hide();
            }
        }

        private void Go(MenuPage page, int selected)
        {
            Page = page;
            Message = string.Empty;
            BuildRows();
            Selected = _rows.Count == 0 ? 0 : Mathf.Clamp(selected, 0, _rows.Count - 1);
            if (page == MenuPage.Status)
            {
                MemberIndex = Selected;
            }

            _dirty = true;
            ShowView();
        }

        // 操作の後に、同じ頁の一覧を作り直す。売って品が無くなったときに指す番号が一覧の外へ出ないよう詰める。
        private void Rebuild()
        {
            if (Page == MenuPage.Closed)
            {
                return;
            }

            BuildRows();
            Selected = _rows.Count == 0 ? 0 : Mathf.Clamp(Selected, 0, _rows.Count - 1);
            _dirty = true;
            ShowView();
        }

        private void ShowView()
        {
            if (!_dirty || Page == MenuPage.Closed)
            {
                return;
            }

            _dirty = false;
            View.Show(StateNow());
        }

        private string ItemNameOf(string itemId)
        {
            var content = Game.Content;
            var key = content.FindItem(itemId)?.NameKey ?? content.FindGear(itemId)?.NameKey;
            return _text.Get(string.IsNullOrEmpty(key) ? itemId : key);
        }

        private string ItemDescriptionOf(string itemId)
        {
            if (string.IsNullOrEmpty(itemId))
            {
                return string.Empty;
            }

            var content = Game.Content;
            var key = content.FindItem(itemId)?.DescriptionKey ?? content.FindGear(itemId)?.DescriptionKey;
            return string.IsNullOrEmpty(key) ? string.Empty : _text.Get(key);
        }

        private string MemberNameOf(PartyMember member)
        {
            return member == null ? string.Empty : _text.Get(string.IsNullOrEmpty(member.Spec.NameKey) ? member.Id : member.Spec.NameKey);
        }

        private void Feedback(bool done, string group, Enum result)
        {
            ScreenSounds.Play(_audio, done ? _sounds.Done : _sounds.Refuse);
            Message = _text.Get(_keys.Result(group, result));
            _dirty = true;
        }

        private void OnDestroy()
        {
            End();
        }

        private void EnsureAudio()
        {
            if (_audio == null)
            {
                _audio = ScreenSounds.NewSource(gameObject);
            }
        }

        private T CreateStandIn<T>(string name)
            where T : Component
        {
            var standIn = new GameObject(name);
            standIn.transform.SetParent(transform, false);
            return standIn.AddComponent<T>();
        }

        private static string Number(long value)
        {
            return value.ToString(CultureInfo.InvariantCulture);
        }

        private static int Wrap(int index, int count)
        {
            return count <= 0 ? -1 : ((index % count) + count) % count;
        }
    }
}

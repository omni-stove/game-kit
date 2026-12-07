using System.Collections.Generic;
using Adv.Core;
using GameKit.Core;
using GameKit.Runtime;

namespace Adv.Runtime
{
    public sealed partial class Bootstrap
    {
        private const string MoveRow = "move";
        private const string TalkRow = "talk";
        private const string EvidenceRow = "evidence";
        private const string ContinueRow = "continue";
        private const string NewGameRow = "newGame";
        private const string SaveRow = "save";
        private const string LoadRow = "load";
        private const string ToTitleRow = "toTitle";

        // 開いた順に積み、キャンセルで 1 つ前の一覧へ戻る。
        private readonly List<MenuFrame> _menus = new List<MenuFrame>();
        private MenuView _menuView;
        private bool _menuShown;

        public enum MenuKind
        {
            // 調査で開く、移動・話を聞く・証拠品の項目
            Commands,
            Places,
            People,
            Topics,

            // 見るだけの証拠品の一覧
            Evidence,

            // 対決で突き付ける証拠品の一覧
            Present,

            // 推理の空欄に入れる候補
            Candidates,

            // 続きから・ロード・はじめから。キャンセルでは閉じない。
            Title,

            // 遊んでいる間に開く、セーブ・ロード・タイトルへ戻る
            System,

            // 書き込むスロット。Id はスロットの番号
            SaveSlots,

            // 読み込むスロット。保存のあるものだけを並べ、Id はスロットの番号
            LoadSlots,
        }

        public bool IsMenuOpen => _menus.Count > 0;

        // 一番手前に開いている一覧。開いていなければ null
        public MenuKind? Menu => IsMenuOpen ? Top.Kind : (MenuKind?)null;

        // 一番手前の一覧の Id の並び。場所・人物・話題・証拠品の Id、移動などの項目は move・talk・evidence、候補はその番号、
        // タイトルは continue・load・newGame、セーブの一覧は save・load・toTitle、スロットはその番号
        public IReadOnlyList<string> MenuIds => IsMenuOpen ? Top.Ids.AsReadOnly() : (IReadOnlyList<string>)System.Array.Empty<string>();

        public int MenuSelected => IsMenuOpen ? Top.Selected : -1;

        public MenuView MenuView
        {
            get
            {
                if (_menuView == null)
                {
                    _menuView = StandIns.CreateOrPrefab<MenuView, StandInMenuView>(_menuPrefab, transform, "Menu (stand-in)");
                    _menuView.Hide();
                }

                return _menuView;
            }
        }

        private MenuFrame Top => _menus[_menus.Count - 1];

        // 項目が 1 つも無い一覧は開かない。
        private void OpenMenu(MenuKind kind, string characterId = "", int blank = -1)
        {
            var ids = MenuIdsOf(kind, characterId, blank);
            if (ids.Count == 0)
            {
                return;
            }

            _menus.Add(new MenuFrame(kind, ids, characterId, blank));
            _sounds.Choose.Play(_audio);
            _screensDirty = true;
        }

        private void CloseMenus()
        {
            if (_menus.Count == 0)
            {
                return;
            }

            _menus.Clear();
            _screensDirty = true;
        }

        private void MenuCommand(NovelCommand command)
        {
            var top = Top;
            switch (command)
            {
                case NovelCommand.Up:
                case NovelCommand.Left:
                    top.Selected = MenuFocus.Move(top.Selected, -1, top.Ids.Count);
                    _sounds.Cursor.Play(_audio);
                    break;
                case NovelCommand.Down:
                case NovelCommand.Right:
                    top.Selected = MenuFocus.Move(top.Selected, 1, top.Ids.Count);
                    _sounds.Cursor.Play(_audio);
                    break;
                case NovelCommand.Cancel:
                    if (top.Kind != MenuKind.Title)
                    {
                        _menus.RemoveAt(_menus.Count - 1);
                    }

                    break;
                case NovelCommand.Menu:
                    if (IsAtTitle)
                    {
                        _menus.RemoveRange(1, _menus.Count - 1);
                    }
                    else
                    {
                        CloseMenus();
                    }

                    break;
                case NovelCommand.Advance:
                    Decide(top);
                    break;
            }
        }

        private void Decide(MenuFrame frame)
        {
            var id = frame.Ids[frame.Selected];
            switch (frame.Kind)
            {
                case MenuKind.Commands:
                    OpenMenu(id == MoveRow ? MenuKind.Places : id == TalkRow ? MenuKind.People : MenuKind.Evidence);
                    break;
                case MenuKind.Places:
                    CloseMenus();
                    MoveTo(id);
                    break;
                case MenuKind.People:
                    OpenMenu(MenuKind.Topics, characterId: id);
                    break;
                case MenuKind.Topics:
                    CloseMenus();
                    Ask(frame.CharacterId, id);
                    break;
                case MenuKind.Present:
                    CloseMenus();
                    Present(id);
                    break;
                case MenuKind.Candidates:
                    if (frame.Blank >= 0 && frame.Blank < _deduction.Length)
                    {
                        _deduction[frame.Blank] = frame.Selected;
                    }

                    _sounds.Choose.Play(_audio);
                    _menus.RemoveAt(_menus.Count - 1);
                    break;
                case MenuKind.Title:
                    if (id == ContinueRow)
                    {
                        (Continue() ? _sounds.Choose : _sounds.Wrong).Play(_audio);
                    }
                    else if (id == LoadRow)
                    {
                        OpenMenu(MenuKind.LoadSlots);
                    }
                    else
                    {
                        _sounds.Choose.Play(_audio);
                        NewGame();
                    }

                    break;
                case MenuKind.System:
                    if (id == SaveRow)
                    {
                        OpenMenu(MenuKind.SaveSlots);
                    }
                    else if (id == LoadRow)
                    {
                        OpenMenu(MenuKind.LoadSlots);
                    }
                    else
                    {
                        _sounds.Choose.Play(_audio);
                        ShowTitle();
                    }

                    break;
                case MenuKind.SaveSlots:
                case MenuKind.LoadSlots:
                    DecideSave(frame);
                    break;
            }
        }

        private List<string> MenuIdsOf(MenuKind kind, string characterId, int blank)
        {
            var ids = new List<string>();
            var investigation = Investigation;
            switch (kind)
            {
                case MenuKind.Commands:
                    if (investigation == null)
                    {
                        break;
                    }

                    if (investigation.OpenPlaces.Count > 1)
                    {
                        ids.Add(MoveRow);
                    }

                    if (investigation.People.Count > 0)
                    {
                        ids.Add(TalkRow);
                    }

                    if (Progress.Evidence.Count > 0)
                    {
                        ids.Add(EvidenceRow);
                    }

                    break;
                case MenuKind.Places:
                    if (investigation == null)
                    {
                        break;
                    }

                    foreach (var place in investigation.OpenPlaces)
                    {
                        if (!ReferenceEquals(place, investigation.Place))
                        {
                            ids.Add(place.PlaceId);
                        }
                    }

                    break;
                case MenuKind.People:
                    if (investigation == null)
                    {
                        break;
                    }

                    foreach (var person in investigation.People)
                    {
                        if (investigation.TopicsOf(person.CharacterId).Count > 0)
                        {
                            ids.Add(person.CharacterId);
                        }
                    }

                    break;
                case MenuKind.Topics:
                    if (investigation == null)
                    {
                        break;
                    }

                    foreach (var topic in investigation.TopicsOf(characterId))
                    {
                        ids.Add(topic.Id);
                    }

                    break;
                case MenuKind.Evidence:
                    ids.AddRange(Progress.Evidence.Ids);
                    break;
                case MenuKind.Present:
                    var run = Confrontation;
                    if (run != null && run.Part.Kind == ConfrontationPartKind.Testimony && !run.IsOver)
                    {
                        ids.AddRange(Progress.Evidence.Ids);
                    }

                    break;
                case MenuKind.Candidates:
                    var deduction = Confrontation?.Part.Deduction;
                    if (deduction != null && blank >= 0 && blank < deduction.Blanks.Count)
                    {
                        var candidates = deduction.Blanks[blank].Candidates;
                        for (var i = 0; i < candidates.Count; i++)
                        {
                            ids.Add(i.ToString(System.Globalization.CultureInfo.InvariantCulture));
                        }
                    }

                    break;
                case MenuKind.Title:
                    if (AnySaved())
                    {
                        ids.Add(ContinueRow);
                        ids.Add(LoadRow);
                    }

                    ids.Add(NewGameRow);
                    break;
                case MenuKind.System:
                    if (CanSave)
                    {
                        ids.Add(SaveRow);
                    }

                    if (AnySaved())
                    {
                        ids.Add(LoadRow);
                    }

                    ids.Add(ToTitleRow);
                    break;
                case MenuKind.SaveSlots:
                    ids.AddRange(SlotIds(false));
                    break;
                case MenuKind.LoadSlots:
                    ids.AddRange(SlotIds(true));
                    break;
            }

            return ids;
        }

        private void ShowMenu()
        {
            HoldWindow();
            if (!IsMenuOpen)
            {
                if (_menuShown && _menuView != null)
                {
                    _menuView.Hide();
                }

                _menuShown = false;
                return;
            }

            var frame = Top;
            var rows = new string[frame.Ids.Count];
            for (var i = 0; i < rows.Length; i++)
            {
                rows[i] = frame.Kind == MenuKind.SaveSlots || frame.Kind == MenuKind.LoadSlots ? SlotText(frame.Ids[i]) : _text.Get(RowKey(frame, i));
            }

            var detailKey = DetailKey(frame, frame.Selected);
            MenuView.Show(_text.Get(TitleKey(frame)), rows, frame.Selected, detailKey.Length > 0 ? _text.Get(detailKey) : string.Empty);
            _menuShown = true;
        }

        // 見出しが無い一覧は空のキーを返し、空の文を出す。
        private string TitleKey(MenuFrame frame)
        {
            switch (frame.Kind)
            {
                case MenuKind.Commands:
                    return Investigation != null ? PlaceNameKey(Investigation.Place.PlaceId) : string.Empty;
                case MenuKind.Places:
                    return _keys.Move;
                case MenuKind.People:
                    return _keys.Talk;
                case MenuKind.Topics:
                    return CharacterNameKey(frame.CharacterId);
                case MenuKind.Evidence:
                    return _keys.Evidence;
                case MenuKind.Present:
                    return _keys.Present;
                case MenuKind.Title:
                    return _keys.Title;
                case MenuKind.System:
                    return _keys.SystemMenu;
                case MenuKind.SaveSlots:
                    return _keys.Save;
                case MenuKind.LoadSlots:
                    return _keys.Load;
                default:
                    var deduction = Confrontation?.Part.Deduction;
                    return deduction != null && frame.Blank >= 0 && frame.Blank < deduction.Blanks.Count ? deduction.Blanks[frame.Blank].PromptKey : string.Empty;
            }
        }

        private string RowKey(MenuFrame frame, int index)
        {
            var id = frame.Ids[index];
            switch (frame.Kind)
            {
                case MenuKind.Commands:
                    return id == MoveRow ? _keys.Move : id == TalkRow ? _keys.Talk : _keys.Evidence;
                case MenuKind.Places:
                    return PlaceNameKey(id);
                case MenuKind.People:
                    return CharacterNameKey(id);
                case MenuKind.Topics:
                    foreach (var topic in Investigation.TopicsOf(frame.CharacterId))
                    {
                        if (string.Equals(topic.Id, id, System.StringComparison.Ordinal))
                        {
                            return topic.NameKey;
                        }
                    }

                    return id;
                case MenuKind.Evidence:
                case MenuKind.Present:
                    return EvidenceNameKey(id);
                case MenuKind.Title:
                case MenuKind.System:
                    return id == ContinueRow ? _keys.Continue
                        : id == LoadRow ? _keys.Load
                        : id == NewGameRow ? _keys.NewGame
                        : id == SaveRow ? _keys.Save
                        : _keys.ToTitle;
                default:
                    return CandidateNameKey(Confrontation.Part.Deduction.Blanks[frame.Blank].Candidates[index]);
            }
        }

        // 説明の無い項目は空のキーを返す。
        private string DetailKey(MenuFrame frame, int index)
        {
            if (index < 0 || index >= frame.Ids.Count)
            {
                return string.Empty;
            }

            var id = frame.Ids[index];
            switch (frame.Kind)
            {
                case MenuKind.Places:
                    var place = Content.Catalog.FindPlace(id);
                    return place != null ? place.DescriptionKey : string.Empty;
                case MenuKind.Evidence:
                case MenuKind.Present:
                    return EvidenceDescriptionKey(id);
                default:
                    return string.Empty;
            }
        }

        private string PlaceNameKey(string placeId)
        {
            var place = Content.Catalog.FindPlace(placeId);
            return place != null ? place.NameKey : placeId;
        }

        private string CharacterNameKey(string characterId)
        {
            var character = Content.Catalog.FindCharacter(characterId);
            return character != null ? character.NameKey : characterId;
        }

        // 調査の中では、フラグで書き換えた名前と説明を使う。
        private string EvidenceNameKey(string evidenceId)
        {
            if (Investigation != null)
            {
                return Investigation.NameKeyOf(evidenceId);
            }

            var evidence = Content.Catalog.FindEvidence(evidenceId);
            return evidence != null ? evidence.NameKey : evidenceId;
        }

        private string EvidenceDescriptionKey(string evidenceId)
        {
            if (Investigation != null)
            {
                return Investigation.DescriptionKeyOf(evidenceId);
            }

            var evidence = Content.Catalog.FindEvidence(evidenceId);
            return evidence != null ? evidence.DescriptionKey : string.Empty;
        }

        private sealed class MenuFrame
        {
            public MenuFrame(MenuKind kind, List<string> ids, string characterId, int blank)
            {
                Kind = kind;
                Ids = ids;
                CharacterId = characterId ?? string.Empty;
                Blank = blank;
            }

            public MenuKind Kind { get; }

            public List<string> Ids { get; }

            public string CharacterId { get; }

            public int Blank { get; }

            public int Selected { get; set; }
        }
    }
}

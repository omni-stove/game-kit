using System;
using UnityEngine;

namespace Adv.Runtime
{
    // 調査と対決の画面・タイトル・セーブの一覧に出す、事件の JSON に無い文言のキー。文はゲームの表で引くので、ここにはキーと既定値だけを持つ。
    [Serializable]
    public sealed class ScreenKeys
    {
        public const string DefaultMove = "adv.investigation.move";
        public const string DefaultTalk = "adv.investigation.talk";
        public const string DefaultEvidence = "adv.evidence";
        public const string DefaultPresent = "adv.confrontation.present";
        public const string DefaultSubmit = "adv.deduction.submit";
        public const string DefaultUnfilled = "adv.deduction.unfilled";
        public const string DefaultGameOver = "adv.confrontation.gameOver";
        public const string DefaultTitle = "adv.title";
        public const string DefaultNewGame = "adv.title.newGame";
        public const string DefaultContinue = "adv.title.continue";
        public const string DefaultSystemMenu = "adv.system";
        public const string DefaultSave = "adv.system.save";
        public const string DefaultLoad = "adv.system.load";
        public const string DefaultToTitle = "adv.system.toTitle";
        public const string DefaultSlot = "adv.slot";
        public const string DefaultEmptySlot = "adv.slot.empty";
        public const string DefaultBrokenSlot = "adv.slot.broken";
        public const string DefaultCleared = "adv.slot.cleared";

        [SerializeField, Tooltip("調査の一覧で、場所を移る項目と場所の一覧の見出し")]
        private string _move = DefaultMove;

        [SerializeField, Tooltip("調査の一覧で、話を聞く項目と人物の一覧の見出し")]
        private string _talk = DefaultTalk;

        [SerializeField, Tooltip("証拠品の一覧を開く項目と、その一覧の見出し")]
        private string _evidence = DefaultEvidence;

        [SerializeField, Tooltip("突き付ける証拠品の一覧の見出し")]
        private string _present = DefaultPresent;

        [SerializeField, Tooltip("推理の空欄を埋め終えて答えを出す項目")]
        private string _submit = DefaultSubmit;

        [SerializeField, Tooltip("推理のまだ埋めていない空欄")]
        private string _unfilled = DefaultUnfilled;

        [SerializeField, Tooltip("対決でゲージが尽きたときに出す文")]
        private string _gameOver = DefaultGameOver;

        [SerializeField, Tooltip("タイトルの一覧の見出し (事件の題)")]
        private string _title = DefaultTitle;

        [SerializeField, Tooltip("タイトルで事件を最初から遊ぶ項目")]
        private string _newGame = DefaultNewGame;

        [SerializeField, Tooltip("タイトルで最も新しい保存から続ける項目")]
        private string _continue = DefaultContinue;

        [SerializeField, Tooltip("遊んでいる間に開く、セーブ・ロード・タイトルへ戻るの一覧の見出し")]
        private string _systemMenu = DefaultSystemMenu;

        [SerializeField, Tooltip("セーブする項目と、書き込むスロットの一覧の見出し")]
        private string _save = DefaultSave;

        [SerializeField, Tooltip("ロードする項目と、読み込むスロットの一覧の見出し")]
        private string _load = DefaultLoad;

        [SerializeField, Tooltip("タイトルへ戻る項目")]
        private string _toTitle = DefaultToTitle;

        [SerializeField, Tooltip("保存のあるスロットの行。{0} が番号、{1} が章の名前、{2} が保存した日時")]
        private string _slot = DefaultSlot;

        [SerializeField, Tooltip("空のスロットの行。{0} が番号")]
        private string _emptySlot = DefaultEmptySlot;

        [SerializeField, Tooltip("読めないスロットの行。{0} が番号")]
        private string _brokenSlot = DefaultBrokenSlot;

        [SerializeField, Tooltip("事件を終えた後の保存で、章の名前の代わりに出す文")]
        private string _cleared = DefaultCleared;

        public ScreenKeys()
        {
        }

        public ScreenKeys(
            string move = DefaultMove,
            string talk = DefaultTalk,
            string evidence = DefaultEvidence,
            string present = DefaultPresent,
            string submit = DefaultSubmit,
            string unfilled = DefaultUnfilled,
            string gameOver = DefaultGameOver,
            string title = DefaultTitle,
            string newGame = DefaultNewGame,
            string continueGame = DefaultContinue,
            string systemMenu = DefaultSystemMenu,
            string save = DefaultSave,
            string load = DefaultLoad,
            string toTitle = DefaultToTitle,
            string slot = DefaultSlot,
            string emptySlot = DefaultEmptySlot,
            string brokenSlot = DefaultBrokenSlot,
            string cleared = DefaultCleared)
        {
            _move = move;
            _talk = talk;
            _evidence = evidence;
            _present = present;
            _submit = submit;
            _unfilled = unfilled;
            _gameOver = gameOver;
            _title = title;
            _newGame = newGame;
            _continue = continueGame;
            _systemMenu = systemMenu;
            _save = save;
            _load = load;
            _toTitle = toTitle;
            _slot = slot;
            _emptySlot = emptySlot;
            _brokenSlot = brokenSlot;
            _cleared = cleared;
        }

        // Inspector で欄を空にしても、引くキーが無くならないよう既定値へ戻す。
        public string Move => Or(_move, DefaultMove);

        public string Talk => Or(_talk, DefaultTalk);

        public string Evidence => Or(_evidence, DefaultEvidence);

        public string Present => Or(_present, DefaultPresent);

        public string Submit => Or(_submit, DefaultSubmit);

        public string Unfilled => Or(_unfilled, DefaultUnfilled);

        public string GameOver => Or(_gameOver, DefaultGameOver);

        public string Title => Or(_title, DefaultTitle);

        public string NewGame => Or(_newGame, DefaultNewGame);

        public string Continue => Or(_continue, DefaultContinue);

        public string SystemMenu => Or(_systemMenu, DefaultSystemMenu);

        public string Save => Or(_save, DefaultSave);

        public string Load => Or(_load, DefaultLoad);

        public string ToTitle => Or(_toTitle, DefaultToTitle);

        public string Slot => Or(_slot, DefaultSlot);

        public string EmptySlot => Or(_emptySlot, DefaultEmptySlot);

        public string BrokenSlot => Or(_brokenSlot, DefaultBrokenSlot);

        public string Cleared => Or(_cleared, DefaultCleared);

        private static string Or(string key, string fallback)
        {
            return string.IsNullOrEmpty(key) ? fallback : key;
        }
    }
}

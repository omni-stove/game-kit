using System;
using UnityEngine;

namespace Rpg.Runtime
{
    // タイトル・セーブとロードの一覧・全滅・クリアの画面に出す文言のキー。文はゲームの表で引くので、ここにはキーと既定値だけを持つ。
    [Serializable]
    public sealed class AdventureKeys
    {
        public const string DefaultTitle = "rpg.title";
        public const string DefaultContinue = "rpg.title.continue";
        public const string DefaultLoad = "rpg.title.load";
        public const string DefaultNewGame = "rpg.title.newGame";
        public const string DefaultSave = "rpg.save";
        public const string DefaultSlot = "rpg.slot";
        public const string DefaultEmptySlot = "rpg.slot.empty";
        public const string DefaultBrokenSlot = "rpg.slot.broken";
        public const string DefaultSaveFailed = "rpg.save.failed";
        public const string DefaultGameOver = "rpg.gameOver";
        public const string DefaultGameOverMessage = "rpg.gameOver.message";
        public const string DefaultCleared = "rpg.cleared";
        public const string DefaultClearedMessage = "rpg.cleared.message";
        public const string DefaultToTitle = "rpg.toTitle";

        [SerializeField, Tooltip("タイトルの見出し (ゲームの題名)")]
        private string _title = DefaultTitle;

        [SerializeField, Tooltip("タイトル: 続きから (最も新しい保存から続ける)")]
        private string _continue = DefaultContinue;

        [SerializeField, Tooltip("タイトル: ロード (スロットを選んで続ける)。ロードの一覧の見出しにも使う")]
        private string _load = DefaultLoad;

        [SerializeField, Tooltip("タイトル: はじめから")]
        private string _newGame = DefaultNewGame;

        [SerializeField, Tooltip("セーブの一覧の見出し")]
        private string _save = DefaultSave;

        [SerializeField, Tooltip("保存のあるスロットの行。{0} 番号 {1} マップの名前 {2} 保存した日時で埋める")]
        private string _slot = DefaultSlot;

        [SerializeField, Tooltip("空のスロットの行。{0} を番号で埋める")]
        private string _emptySlot = DefaultEmptySlot;

        [SerializeField, Tooltip("読めない保存のスロットの行。{0} を番号で埋める")]
        private string _brokenSlot = DefaultBrokenSlot;

        [SerializeField, Tooltip("セーブかロードに失敗したときの文")]
        private string _saveFailed = DefaultSaveFailed;

        [SerializeField, Tooltip("全滅の画面の見出し")]
        private string _gameOver = DefaultGameOver;

        [SerializeField, Tooltip("全滅の画面の文")]
        private string _gameOverMessage = DefaultGameOverMessage;

        [SerializeField, Tooltip("クリアの画面の見出し")]
        private string _cleared = DefaultCleared;

        [SerializeField, Tooltip("クリアの画面の文")]
        private string _clearedMessage = DefaultClearedMessage;

        [SerializeField, Tooltip("全滅とクリアの画面の、タイトルへ戻る項目")]
        private string _toTitle = DefaultToTitle;

        public string Title => Or(_title, DefaultTitle);

        public string Continue => Or(_continue, DefaultContinue);

        public string Load => Or(_load, DefaultLoad);

        public string NewGame => Or(_newGame, DefaultNewGame);

        public string Save => Or(_save, DefaultSave);

        public string Slot => Or(_slot, DefaultSlot);

        public string EmptySlot => Or(_emptySlot, DefaultEmptySlot);

        public string BrokenSlot => Or(_brokenSlot, DefaultBrokenSlot);

        public string SaveFailed => Or(_saveFailed, DefaultSaveFailed);

        public string GameOver => Or(_gameOver, DefaultGameOver);

        public string GameOverMessage => Or(_gameOverMessage, DefaultGameOverMessage);

        public string Cleared => Or(_cleared, DefaultCleared);

        public string ClearedMessage => Or(_clearedMessage, DefaultClearedMessage);

        public string ToTitle => Or(_toTitle, DefaultToTitle);

        // Inspector で欄を空にしても、引くキーが無くならないよう既定値へ戻す。
        private static string Or(string key, string fallback)
        {
            return string.IsNullOrEmpty(key) ? fallback : key;
        }
    }
}

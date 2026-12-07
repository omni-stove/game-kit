using System;
using GameKit.Core;
using UnityEngine;

namespace GameKit.Runtime
{
    // タイトルとセーブ・ロードの一覧のキーを Inspector で変える欄。既定のキーは kit ごとに違うので、kit の型が継いで Defaults で渡す。
    [Serializable]
    public abstract class StorySaveKeys
    {
        [SerializeField, Tooltip("タイトルの見出し (ゲームの題名)")]
        private string _title;

        [SerializeField, Tooltip("タイトルで、はじめから遊ぶ項目")]
        private string _newGame;

        [SerializeField, Tooltip("タイトルで、最も新しい保存から続ける項目")]
        private string _continue;

        [SerializeField, Tooltip("セーブする項目と、書き込むスロットの一覧の見出し")]
        private string _save;

        [SerializeField, Tooltip("ロードする項目と、読み込むスロットの一覧の見出し")]
        private string _load;

        [SerializeField, Tooltip("タイトルへ戻る項目")]
        private string _toTitle;

        [SerializeField, Tooltip("保存のあるスロットの行。{0} 番号 {1} 章やマップの名前 {2} 保存した日時で埋める")]
        private string _slot;

        [SerializeField, Tooltip("空のスロットの行。{0} を番号で埋める")]
        private string _emptySlot;

        [SerializeField, Tooltip("読めない保存のスロットの行。{0} を番号で埋める")]
        private string _brokenSlot;

        [SerializeField, Tooltip("クリアしたことを表す文。クリアの画面の見出しや、クリアした後の保存の章の名前に使う")]
        private string _cleared;

        protected StorySaveKeys(StorySaveKeySet defaults)
        {
            if (defaults == null)
            {
                throw new ArgumentNullException(nameof(defaults));
            }

            _title = defaults.Title;
            _newGame = defaults.NewGame;
            _continue = defaults.Continue;
            _save = defaults.Save;
            _load = defaults.Load;
            _toTitle = defaults.ToTitle;
            _slot = defaults.Slot;
            _emptySlot = defaults.EmptySlot;
            _brokenSlot = defaults.BrokenSlot;
            _cleared = defaults.Cleared;
        }

        // 空の欄は Defaults のキーに戻すので、空を渡してもよい。
        protected StorySaveKeys(
            string title,
            string newGame,
            string continueGame,
            string save,
            string load,
            string toTitle,
            string slot,
            string emptySlot,
            string brokenSlot,
            string cleared)
        {
            _title = title;
            _newGame = newGame;
            _continue = continueGame;
            _save = save;
            _load = load;
            _toTitle = toTitle;
            _slot = slot;
            _emptySlot = emptySlot;
            _brokenSlot = brokenSlot;
            _cleared = cleared;
        }

        public string Title => TextKeys.Or(_title, Defaults.Title);

        public string NewGame => TextKeys.Or(_newGame, Defaults.NewGame);

        public string Continue => TextKeys.Or(_continue, Defaults.Continue);

        public string Save => TextKeys.Or(_save, Defaults.Save);

        public string Load => TextKeys.Or(_load, Defaults.Load);

        public string ToTitle => TextKeys.Or(_toTitle, Defaults.ToTitle);

        public string Slot => TextKeys.Or(_slot, Defaults.Slot);

        public string EmptySlot => TextKeys.Or(_emptySlot, Defaults.EmptySlot);

        public string BrokenSlot => TextKeys.Or(_brokenSlot, Defaults.BrokenSlot);

        public string Cleared => TextKeys.Or(_cleared, Defaults.Cleared);

        // 欄を Inspector で書き換えた後の値で、引くたびに作り直す。
        public StorySaveKeySet Story => new StorySaveKeySet(Title, NewGame, Continue, Save, Load, ToTitle, Slot, EmptySlot, BrokenSlot, Cleared);

        // Unity が欄を読み直すときはコンストラクターの引数を通らないので、既定のキーは型ごとの値として引く。
        protected abstract StorySaveKeySet Defaults { get; }
    }
}

using System;

namespace GameKit.Core
{
    // タイトルとセーブ・ロードの一覧で、ジャンルに依らず引く文のキー。文はゲームの表で引くので、ここにはキーだけを持つ。
    public sealed class StorySaveKeySet
    {
        public StorySaveKeySet(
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
            Title = Require(title, nameof(title));
            NewGame = Require(newGame, nameof(newGame));
            Continue = Require(continueGame, nameof(continueGame));
            Save = Require(save, nameof(save));
            Load = Require(load, nameof(load));
            ToTitle = Require(toTitle, nameof(toTitle));
            Slot = Require(slot, nameof(slot));
            EmptySlot = Require(emptySlot, nameof(emptySlot));
            BrokenSlot = Require(brokenSlot, nameof(brokenSlot));
            Cleared = Require(cleared, nameof(cleared));
        }

        public string Title { get; }

        public string NewGame { get; }

        public string Continue { get; }

        public string Save { get; }

        public string Load { get; }

        public string ToTitle { get; }

        // {0} 番号 {1} 章やマップの名前 {2} 保存した日時
        public string Slot { get; }

        // {0} 番号
        public string EmptySlot { get; }

        // {0} 番号
        public string BrokenSlot { get; }

        public string Cleared { get; }

        private static string Require(string key, string name)
        {
            if (key == null)
            {
                throw new ArgumentNullException(name);
            }

            if (key.Length == 0)
            {
                throw new ArgumentException("key must not be empty", name);
            }

            return key;
        }
    }
}

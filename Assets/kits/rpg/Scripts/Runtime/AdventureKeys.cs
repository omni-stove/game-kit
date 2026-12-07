using System;
using GameKit.Core;
using GameKit.Runtime;
using UnityEngine;

namespace Rpg.Runtime
{
    // タイトル・セーブとロードの一覧・全滅・クリアの画面に出す文言のキー。文はゲームの表で引くので、ここにはキーと既定値だけを持つ。
    // ほかのジャンルと同じタイトルとセーブの一覧のキーは StorySaveKeys の欄に持つ。
    [Serializable]
    public sealed class AdventureKeys : StorySaveKeys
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

        private static readonly StorySaveKeySet _storyDefaults = new StorySaveKeySet(
            DefaultTitle,
            DefaultNewGame,
            DefaultContinue,
            DefaultSave,
            DefaultLoad,
            DefaultToTitle,
            DefaultSlot,
            DefaultEmptySlot,
            DefaultBrokenSlot,
            DefaultCleared);

        [SerializeField, Tooltip("セーブかロードに失敗したときの文")]
        private string _saveFailed = DefaultSaveFailed;

        [SerializeField, Tooltip("全滅の画面の見出し")]
        private string _gameOver = DefaultGameOver;

        [SerializeField, Tooltip("全滅の画面の文")]
        private string _gameOverMessage = DefaultGameOverMessage;

        [SerializeField, Tooltip("クリアの画面の文")]
        private string _clearedMessage = DefaultClearedMessage;

        public AdventureKeys()
            : base(_storyDefaults)
        {
        }

        public string SaveFailed => TextKeys.Or(_saveFailed, DefaultSaveFailed);

        public string GameOver => TextKeys.Or(_gameOver, DefaultGameOver);

        public string GameOverMessage => TextKeys.Or(_gameOverMessage, DefaultGameOverMessage);

        public string ClearedMessage => TextKeys.Or(_clearedMessage, DefaultClearedMessage);

        protected override StorySaveKeySet Defaults => _storyDefaults;
    }
}

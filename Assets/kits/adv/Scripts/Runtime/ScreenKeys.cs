using System;
using GameKit.Core;
using GameKit.Runtime;
using UnityEngine;

namespace Adv.Runtime
{
    // 調査と対決の画面・タイトル・セーブの一覧に出す、事件の JSON に無い文言のキー。文はゲームの表で引くので、ここにはキーと既定値だけを持つ。
    // ほかのジャンルと同じタイトルとセーブの一覧のキーは StorySaveKeys の欄に持つ。
    [Serializable]
    public sealed class ScreenKeys : StorySaveKeys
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
        public const string DefaultSettings = "adv.system.settings";
        public const string DefaultSlot = "adv.slot";
        public const string DefaultEmptySlot = "adv.slot.empty";
        public const string DefaultBrokenSlot = "adv.slot.broken";
        public const string DefaultCleared = "adv.slot.cleared";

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

        [SerializeField, Tooltip("遊んでいる間に開く、セーブ・ロード・タイトルへ戻るの一覧の見出し")]
        private string _systemMenu = DefaultSystemMenu;

        [SerializeField, Tooltip("遊んでいる間に開く一覧で、音量や操作の設定を開く項目")]
        private string _settings = DefaultSettings;

        public ScreenKeys()
            : base(_storyDefaults)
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
            string cleared = DefaultCleared,
            string settings = DefaultSettings)
            : base(title, newGame, continueGame, save, load, toTitle, slot, emptySlot, brokenSlot, cleared)
        {
            _settings = settings;
            _move = move;
            _talk = talk;
            _evidence = evidence;
            _present = present;
            _submit = submit;
            _unfilled = unfilled;
            _gameOver = gameOver;
            _systemMenu = systemMenu;
        }

        public string Move => TextKeys.Or(_move, DefaultMove);

        public string Talk => TextKeys.Or(_talk, DefaultTalk);

        public string Evidence => TextKeys.Or(_evidence, DefaultEvidence);

        public string Present => TextKeys.Or(_present, DefaultPresent);

        public string Submit => TextKeys.Or(_submit, DefaultSubmit);

        public string Unfilled => TextKeys.Or(_unfilled, DefaultUnfilled);

        public string GameOver => TextKeys.Or(_gameOver, DefaultGameOver);

        public string SystemMenu => TextKeys.Or(_systemMenu, DefaultSystemMenu);

        public string Settings => TextKeys.Or(_settings, DefaultSettings);

        protected override StorySaveKeySet Defaults => _storyDefaults;
    }
}

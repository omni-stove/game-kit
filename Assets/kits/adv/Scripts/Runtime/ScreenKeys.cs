using System;
using UnityEngine;

namespace Adv.Runtime
{
    // 調査と対決の画面に出す、事件の JSON に無い文言のキー。文はゲームの表で引くので、ここにはキーと既定値だけを持つ。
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
            string gameOver = DefaultGameOver)
        {
            _move = move;
            _talk = talk;
            _evidence = evidence;
            _present = present;
            _submit = submit;
            _unfilled = unfilled;
            _gameOver = gameOver;
        }

        // Inspector で欄を空にしても、引くキーが無くならないよう既定値へ戻す。
        public string Move => Or(_move, DefaultMove);

        public string Talk => Or(_talk, DefaultTalk);

        public string Evidence => Or(_evidence, DefaultEvidence);

        public string Present => Or(_present, DefaultPresent);

        public string Submit => Or(_submit, DefaultSubmit);

        public string Unfilled => Or(_unfilled, DefaultUnfilled);

        public string GameOver => Or(_gameOver, DefaultGameOver);

        private static string Or(string key, string fallback)
        {
            return string.IsNullOrEmpty(key) ? fallback : key;
        }
    }
}

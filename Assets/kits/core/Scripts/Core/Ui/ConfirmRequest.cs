using System;

namespace GameKit.Core
{
    // 確認ダイアログに出す問い・はい・いいえを文言キーで持つ。文は出すときに表で引くので、言語を切り替えても同じ要求のまま出し直せる。
    public sealed class ConfirmRequest
    {
        public ConfirmRequest(string questionKey, string yesKey, string noKey, bool irreversible = false)
        {
            QuestionKey = Key(questionKey, nameof(questionKey));
            YesKey = Key(yesKey, nameof(yesKey));
            NoKey = Key(noKey, nameof(noKey));
            Irreversible = irreversible;
        }

        public string QuestionKey { get; }

        public string YesKey { get; }

        public string NoKey { get; }

        // 上書き・削除のように取り返しのつかない操作か。
        public bool Irreversible { get; }

        // 決定を続けて押しても取り返しのつかない操作が進まないよう、そういう操作では「いいえ」を先に選んでおく。
        public ConfirmAnswer InitialAnswer => Irreversible ? ConfirmAnswer.No : ConfirmAnswer.Yes;

        private static string Key(string key, string paramName)
        {
            if (string.IsNullOrWhiteSpace(key))
            {
                throw new ArgumentException(paramName + " must not be empty", paramName);
            }

            return key.Trim();
        }
    }
}

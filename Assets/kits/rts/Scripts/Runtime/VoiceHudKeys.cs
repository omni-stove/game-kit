using System;
using UnityEngine;

namespace Rts.Runtime
{
    // 声の欄に出す文の文言キー。文そのものを持たないのは、キットの進行から表示の文を外し、言語ごとの文を文言の表に置くため。
    // 前置きで終わるキーは、後ろに命令の Id・断った訳 (VoiceOrderRefusals.KeyOf)・認識の結果 (VoiceCommandOutcomes.KeyOf) を付けて引く。
    [Serializable]
    public sealed class VoiceHudKeys
    {
        public const string DefaultPushToTalkKey = "rts.voice.hud.pushToTalk";
        public const string DefaultOpenMicKey = "rts.voice.hud.openMic";
        public const string DefaultOrderKeyPrefix = "rts.voice.hud.order.";
        public const string DefaultRefusedKeyPrefix = "rts.voice.hud.refused.";
        public const string DefaultHeardKeyPrefix = "rts.voice.hud.heard.";
        public const string DefaultAllSquadsKey = "rts.voice.hud.allSquads";
        public const string DefaultLastTargetKey = "rts.voice.hud.lastTarget";

        [SerializeField, Tooltip("押して話すキーの案内。{0} にキーの名前が入る")]
        private string _pushToTalk = DefaultPushToTalkKey;

        [SerializeField, Tooltip("声を拾い続ける設定のときの案内")]
        private string _openMic = DefaultOpenMicKey;

        [SerializeField, Tooltip("決まった命令の前置き。後ろに命令の Id (move・attack・produce など) を付け、{0} 班・{1} 行き先・{2} ユニット・{3} 建物・{4} 数を入れる")]
        private string _orderPrefix = DefaultOrderKeyPrefix;

        [SerializeField, Tooltip("命令を断った訳の前置き。後ろに noUnits・noTarget などを付ける")]
        private string _refusedPrefix = DefaultRefusedKeyPrefix;

        [SerializeField, Tooltip("命令まで届かなかった訳の前置き。後ろに noSpeech・noGrammar・recognizerUnavailable・recognizerFailed・matchEnded を付ける")]
        private string _heardPrefix = DefaultHeardKeyPrefix;

        [SerializeField, Tooltip("全軍への命令で、班の名前の代わりに出す")]
        private string _allSquads = DefaultAllSquadsKey;

        [SerializeField, Tooltip("目印でも相手の種類でもない行き先 (さっき指した所など) に出す")]
        private string _lastTarget = DefaultLastTargetKey;

        public VoiceHudKeys()
        {
        }

        public VoiceHudKeys(
            string pushToTalk = DefaultPushToTalkKey,
            string openMic = DefaultOpenMicKey,
            string orderPrefix = DefaultOrderKeyPrefix,
            string refusedPrefix = DefaultRefusedKeyPrefix,
            string heardPrefix = DefaultHeardKeyPrefix,
            string allSquads = DefaultAllSquadsKey,
            string lastTarget = DefaultLastTargetKey)
        {
            _pushToTalk = pushToTalk;
            _openMic = openMic;
            _orderPrefix = orderPrefix;
            _refusedPrefix = refusedPrefix;
            _heardPrefix = heardPrefix;
            _allSquads = allSquads;
            _lastTarget = lastTarget;
        }

        // Inspector で空にした欄は既定のキーで引く。空のキーでは文言の表を引けないため。
        public string PushToTalk => Or(_pushToTalk, DefaultPushToTalkKey);

        public string OpenMic => Or(_openMic, DefaultOpenMicKey);

        public string OrderPrefix => Or(_orderPrefix, DefaultOrderKeyPrefix);

        public string RefusedPrefix => Or(_refusedPrefix, DefaultRefusedKeyPrefix);

        public string HeardPrefix => Or(_heardPrefix, DefaultHeardKeyPrefix);

        public string AllSquads => Or(_allSquads, DefaultAllSquadsKey);

        public string LastTarget => Or(_lastTarget, DefaultLastTargetKey);

        private static string Or(string key, string fallback)
        {
            return string.IsNullOrWhiteSpace(key) ? fallback : key.Trim();
        }
    }
}

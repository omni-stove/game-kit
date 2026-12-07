using System;
using UnityEngine;

namespace GameKit.Runtime
{
    // 声の欄に出す文の文言キー。文そのものを持たないのは、キットの進行から表示の文を外し、言語ごとの文を文言の表に置くため。
    // 前置きで終わるキーは、後ろに命令の Id・断った訳・認識の結果 (VoiceCommandOutcomes.KeyOf) を付けて引く。
    // 欄を空にしたキーは KeyPrefix の後ろに決まった名前 (pushToTalk・order. など) を付けて引く。ゲームは前置きだけを替えれば、自分の文言の表のキーにそろえられる。
    [Serializable]
    public sealed class VoiceHudKeys
    {
        public const string DefaultKeyPrefix = "voice.hud.";
        public const string PushToTalkName = "pushToTalk";
        public const string OpenMicName = "openMic";
        public const string OrderPrefixName = "order.";
        public const string RefusedPrefixName = "refused.";
        public const string HeardPrefixName = "heard.";
        public const string AllSquadsName = "allSquads";
        public const string LastTargetName = "lastTarget";

        [SerializeField, Tooltip("空にしたキーの前置き。後ろに pushToTalk・openMic・order.・refused.・heard.・allSquads・lastTarget を付けて引く")]
        private string _keyPrefix = DefaultKeyPrefix;

        [SerializeField, Tooltip("押して話すキーの案内。{0} にキーの名前が入る。空なら前置き + pushToTalk")]
        private string _pushToTalk = string.Empty;

        [SerializeField, Tooltip("声を拾い続ける設定のときの案内。空なら前置き + openMic")]
        private string _openMic = string.Empty;

        [SerializeField, Tooltip("決まった命令の前置き。後ろに命令の Id を付ける。空なら前置き + order.")]
        private string _orderPrefix = string.Empty;

        [SerializeField, Tooltip("命令を断った訳の前置き。後ろに断った訳のキーを付ける。空なら前置き + refused.")]
        private string _refusedPrefix = string.Empty;

        [SerializeField, Tooltip("命令まで届かなかった訳の前置き。後ろに noSpeech・noGrammar・recognizerUnavailable・recognizerFailed などを付ける。空なら前置き + heard.")]
        private string _heardPrefix = string.Empty;

        [SerializeField, Tooltip("全員への命令で、班の名前の代わりに出す。空なら前置き + allSquads")]
        private string _allSquads = string.Empty;

        [SerializeField, Tooltip("目印でも相手の種類でもない行き先 (さっき指した所など) に出す。空なら前置き + lastTarget")]
        private string _lastTarget = string.Empty;

        public VoiceHudKeys()
        {
        }

        public VoiceHudKeys(
            string keyPrefix,
            string pushToTalk = null,
            string openMic = null,
            string orderPrefix = null,
            string refusedPrefix = null,
            string heardPrefix = null,
            string allSquads = null,
            string lastTarget = null)
        {
            _keyPrefix = keyPrefix;
            _pushToTalk = pushToTalk;
            _openMic = openMic;
            _orderPrefix = orderPrefix;
            _refusedPrefix = refusedPrefix;
            _heardPrefix = heardPrefix;
            _allSquads = allSquads;
            _lastTarget = lastTarget;
        }

        // 空の前置きでは、別のゲームや部品のキーと見分けられなくなるので、既定の前置きに戻す。
        public string KeyPrefix => string.IsNullOrWhiteSpace(_keyPrefix) ? DefaultKeyPrefix : _keyPrefix.Trim();

        public string PushToTalk => Or(_pushToTalk, PushToTalkName);

        public string OpenMic => Or(_openMic, OpenMicName);

        public string OrderPrefix => Or(_orderPrefix, OrderPrefixName);

        public string RefusedPrefix => Or(_refusedPrefix, RefusedPrefixName);

        public string HeardPrefix => Or(_heardPrefix, HeardPrefixName);

        public string AllSquads => Or(_allSquads, AllSquadsName);

        public string LastTarget => Or(_lastTarget, LastTargetName);

        // 空のキーでは文言の表を引けないため、空の欄は前置きから作る。
        private string Or(string key, string name)
        {
            return string.IsNullOrWhiteSpace(key) ? KeyPrefix + name : key.Trim();
        }
    }
}

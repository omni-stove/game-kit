using System;
using System.Collections.Generic;
using GameKit.Runtime;
using Rts.Core;
using UnityEngine;

namespace Rts.Runtime
{
    // 返事の文言キー (VoiceReply.TextKey) に当てる声の素材。話し手の文言キーを書けば、その話し手のときだけ使う。
    [Serializable]
    public sealed class VoiceReplyClip
    {
        [SerializeField, Tooltip("返事の文言キー (rts.voice.reply.accepted など)")]
        private string _textKey = string.Empty;

        [SerializeField, Tooltip("話し手の文言キー (班の nameKey など)。空ならどの話し手にも使う")]
        private string _speakerKey = string.Empty;

        [SerializeField]
        private AssetOverride<AudioClip> _clip;

        public VoiceReplyClip()
        {
        }

        public VoiceReplyClip(string textKey, AudioClip clip, string speakerKey = null)
        {
            _textKey = textKey ?? string.Empty;
            _speakerKey = speakerKey ?? string.Empty;
            _clip = clip;
        }

        public string TextKey => _textKey ?? string.Empty;

        public string SpeakerKey => _speakerKey ?? string.Empty;

        public AssetOverride<AudioClip> Clip => _clip;

        // 話し手まで合う物を先に、無ければ話し手を書いていない物を選ぶ。素材が無ければ null で、字幕だけを出す。
        public static AudioClip Find(IReadOnlyList<VoiceReplyClip> clips, VoiceReply reply)
        {
            _ = reply ?? throw new ArgumentNullException(nameof(reply));
            if (clips == null)
            {
                return null;
            }

            AudioClip any = null;
            foreach (var entry in clips)
            {
                if (entry == null || !entry.Clip.IsSet || !string.Equals(entry.TextKey.Trim(), reply.TextKey, StringComparison.Ordinal))
                {
                    continue;
                }

                var speaker = entry.SpeakerKey.Trim();
                if (speaker.Length == 0)
                {
                    any = any != null ? any : entry.Clip.Asset;
                }
                else if (string.Equals(speaker, reply.SpeakerKey, StringComparison.Ordinal))
                {
                    return entry.Clip.Asset;
                }
            }

            return any;
        }
    }
}

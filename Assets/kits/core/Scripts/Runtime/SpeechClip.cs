using System;
using System.Collections.Generic;
using UnityEngine;

namespace GameKit.Runtime
{
    // 話す文の文言キーに当てる声の素材。話し手の文言キーを書けば、その話し手のときだけ使う。
    [Serializable]
    public sealed class SpeechClip
    {
        [SerializeField, Tooltip("話す文の文言キー")]
        private string _textKey = string.Empty;

        [SerializeField, Tooltip("話し手の文言キー。空ならどの話し手にも使う")]
        private string _speakerKey = string.Empty;

        [SerializeField]
        private AssetOverride<AudioClip> _clip;

        public SpeechClip()
        {
        }

        public SpeechClip(string textKey, AudioClip clip, string speakerKey = null)
        {
            _textKey = textKey ?? string.Empty;
            _speakerKey = speakerKey ?? string.Empty;
            _clip = clip;
        }

        public string TextKey => _textKey ?? string.Empty;

        public string SpeakerKey => _speakerKey ?? string.Empty;

        public AssetOverride<AudioClip> Clip => _clip;

        // 話し手まで合う物を先に、無ければ話し手を書いていない物を選ぶ。素材が無ければ null で、字幕だけを出す。
        public static AudioClip Find(IReadOnlyList<SpeechClip> clips, string speakerKey, string textKey)
        {
            if (speakerKey == null)
            {
                throw new ArgumentNullException(nameof(speakerKey));
            }

            if (textKey == null)
            {
                throw new ArgumentNullException(nameof(textKey));
            }

            if (clips == null)
            {
                return null;
            }

            AudioClip any = null;
            foreach (var entry in clips)
            {
                if (entry == null || !entry.Clip.IsSet || !string.Equals(entry.TextKey.Trim(), textKey, StringComparison.Ordinal))
                {
                    continue;
                }

                var speaker = entry.SpeakerKey.Trim();
                if (speaker.Length == 0)
                {
                    any = any != null ? any : entry.Clip.Asset;
                }
                else if (string.Equals(speaker, speakerKey, StringComparison.Ordinal))
                {
                    return entry.Clip.Asset;
                }
            }

            return any;
        }
    }
}

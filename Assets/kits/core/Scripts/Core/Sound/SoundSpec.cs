using System;
using System.Collections.Generic;

namespace GameKit.Core
{
    public sealed class SoundSpec
    {
        public const int DefaultMaxVoices = 24;

        // 音源をこの数まで作り置くので、書き誤りで音源を作りすぎないよう上を決める。
        public const int MaxVoicesLimit = 128;

        // 鳴らす出来事のキーはゲームごとに違い、どのキットにも当てはまる既定の行は無いので、既定は空にする。
        public static SoundSpec Default { get; } = new SoundSpec();

        public SoundSpec(int maxVoices = DefaultMaxVoices, IReadOnlyList<SoundEntry> sounds = null)
        {
            MaxVoices = SpecGuard.AtLeast(maxVoices, 1, nameof(maxVoices));
            if (MaxVoices > MaxVoicesLimit)
            {
                throw new ArgumentOutOfRangeException(nameof(maxVoices), maxVoices, nameof(maxVoices) + " must be at most " + MaxVoicesLimit);
            }

            Sounds = SpecLists.UniqueById(sounds ?? Array.Empty<SoundEntry>(), e => e.Key, nameof(sounds));
        }

        public int MaxVoices { get; }

        public IReadOnlyList<SoundEntry> Sounds { get; }

        public SoundEntry Find(string key)
        {
            return SpecLists.FindById(Sounds, e => e.Key, key);
        }
    }
}

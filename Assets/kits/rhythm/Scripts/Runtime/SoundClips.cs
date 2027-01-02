using System;
using GameKit.Core;
using GameKit.Runtime;
using UnityEngine;

namespace Rhythm.Runtime
{
    // 曲と補正のクリックは SongClock が dspTime に合わせて鳴らすので、SoundPlayer に鳴らさせず、sounds.json とカタログからクリップだけを引く。
    // 引き方は SoundPlayer と同じで、sounds.json に行があればその clips の頭から、無ければキーと同じ Id のクリップを使う。
    public static class SoundClips
    {
        // どこにも無ければ黙って null を返す。曲はクリック音で、補正のクリックはコードで作った音で代わりに鳴らすため。
        public static AudioClip Find(SoundSpec spec, SoundCatalog catalog, string key)
        {
            if (string.IsNullOrWhiteSpace(key))
            {
                throw new ArgumentException("the sound key must not be empty", nameof(key));
            }

            if (catalog == null)
            {
                return null;
            }

            var entry = spec?.Find(key);
            if (entry == null)
            {
                return catalog.Find(key);
            }

            foreach (var clipId in entry.Clips)
            {
                var clip = catalog.Find(clipId);
                if (clip != null)
                {
                    return clip;
                }
            }

            return null;
        }
    }
}

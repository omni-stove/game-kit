using UnityEngine;

namespace GameKit.Runtime
{
    // 音は仮の物を作れないので、空の欄は鳴らさない。呼ぶ側が欄ごとに確かめずに済むよう、空でも何もせず false を返す。
    // AssetOverride<T> の中に書かないのは、T が AudioClip のときにだけ要る口だから。
    public static class AudioClipOverrides
    {
        public static bool Play(this AssetOverride<AudioClip> clip, AudioSource source)
        {
            if (source == null || !clip.IsSet)
            {
                return false;
            }

            source.PlayOneShot(clip.Asset);
            return true;
        }

        // 同じ曲を流している最中なら頭から鳴らし直さない。場面を移っても曲が切れないようにするため。
        // 欄が空なら流している曲を止める。曲の無い場面で前の場面の曲が残らないようにするため。
        public static bool Loop(this AssetOverride<AudioClip> clip, AudioSource source)
        {
            if (source == null)
            {
                return false;
            }

            if (!clip.IsSet)
            {
                source.Stop();
                source.clip = null;
                return false;
            }

            if (source.clip == clip.Asset && source.isPlaying)
            {
                return true;
            }

            source.clip = clip.Asset;
            source.loop = true;
            source.Play();
            return true;
        }
    }
}

using System;
using System.Text;
using GameKit.Core;

namespace Shooter.Runtime
{
    // どの音を字幕にし、どのキーの文を出すかは Tuning/sound-cue-subtitles の JSON が決め、ここはキーを今の言語の文に変えて並べるだけにする。
    public static class SubtitleText
    {
        public static SoundCueSubtitleSpec Spec => KitTuning.SoundCueSubtitles;

        public static string FarText => GameText.Get(Spec.FarTextKey);

        public static string Format(SoundCue cue)
        {
            return Format(cue, Spec);
        }

        public static string Format(SoundCue cue, SoundCueSubtitleSpec spec)
        {
            if (!TryFormat(cue, spec, out var text))
            {
                throw new ArgumentOutOfRangeException(nameof(cue), cue.KindId, "sound cue kind '" + cue.KindId + "' has no subtitle in the data");
            }

            return text;
        }

        public static bool TryFormat(SoundCue cue, out string text)
        {
            return TryFormat(cue, Spec, out text);
        }

        // data に無い種類は字幕にしない音なので、例外にせず false を返す。
        public static bool TryFormat(SoundCue cue, SoundCueSubtitleSpec spec, out string text)
        {
            if (spec == null)
            {
                throw new ArgumentNullException(nameof(spec));
            }

            if (!spec.TryTextKeys(cue, out var keys))
            {
                text = null;
                return false;
            }

            var builder = new StringBuilder("[");
            for (var i = 0; i < keys.Count; i++)
            {
                if (i > 0)
                {
                    builder.Append(' ');
                }

                builder.Append(GameText.Get(keys[i]));
            }

            text = builder.Append(']').ToString();
            return true;
        }

        public static string KindText(string kindId)
        {
            var kind = Spec.FindKind(kindId);
            if (kind == null)
            {
                throw new ArgumentOutOfRangeException(nameof(kindId), kindId, "sound cue kind '" + kindId + "' has no subtitle in the data");
            }

            return GameText.Get(kind.TextKey);
        }

        public static string DirectionText(SoundCueDirection direction)
        {
            var key = Spec.DirectionTextKey(direction);
            return key == null ? string.Empty : GameText.Get(key);
        }
    }
}

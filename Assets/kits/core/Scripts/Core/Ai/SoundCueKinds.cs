using System;
using System.Collections.Generic;

namespace GameKit.Core
{
    // 種類を列挙にせずキーの文字列にするのは、ゲームが GameKit.Core を変えずに音の種類を足し、そのまま SoundCue の Id として字幕に渡せるようにするため。
    // キーは sound-cue-subtitles の JSON の kinds[].id と同じ値にする。
    public static class SoundCueKinds
    {
        public const string Gunshot = "gunshot";
        public const string Footstep = "footstep";
        public const string Explosion = "explosion";
        public const string Reload = "reload";

        // 投げた物や蹴破った扉のように、銃声でも爆発でもない物音。
        public const string Clatter = "clatter";

        public static IReadOnlyList<string> Names { get; } = Array.AsReadOnly(new[]
        {
            Gunshot, Footstep, Explosion, Reload, Clatter,
        });

        public static bool IsKnown(string kind)
        {
            for (var i = 0; i < Names.Count; i++)
            {
                if (Is(Names[i], kind))
                {
                    return true;
                }
            }

            return false;
        }

        // ゲームが足した種類も通すよう、知っている種類かどうかは見ず、空だけを断る。
        public static string Require(string kind, string paramName)
        {
            if (string.IsNullOrWhiteSpace(kind))
            {
                throw new ArgumentException(paramName + " must not be empty", paramName);
            }

            return kind;
        }

        public static bool Is(string kind, string expected)
        {
            return string.Equals(kind, expected, StringComparison.Ordinal);
        }
    }
}

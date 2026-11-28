using System;
using System.Collections.Generic;

namespace GameKit.Core
{
    // キーをこれまでの列挙 (HudNoticeKind) の名前と同じにするのは、ToString やログに出ていた種類の名前を変えないため。
    public static class HudNoticeKinds
    {
        public const string None = "None";
        public const string CheckpointSaved = "CheckpointSaved";
        public const string CheckpointRestart = "CheckpointRestart";
        public const string NextMatch = "NextMatch";
        public const string IdleWarning = "IdleWarning";
        public const string Downed = "Downed";
        public const string Respawn = "Respawn";
        public const string NoRespawnUntilNextMatch = "NoRespawnUntilNextMatch";
        public const string SpawnProtected = "SpawnProtected";
        public const string StatusEffect = "StatusEffect";

        // 並びは列挙だった頃の数の順。
        public static IReadOnlyList<string> Names { get; } = Array.AsReadOnly(new[]
        {
            None,
            CheckpointSaved,
            CheckpointRestart,
            NextMatch,
            IdleWarning,
            Downed,
            Respawn,
            NoRespawnUntilNextMatch,
            SpawnProtected,
            StatusEffect,
        });

        public static bool IsKnown(string kind)
        {
            for (var i = 0; i < Names.Count; i++)
            {
                if (string.Equals(Names[i], kind, StringComparison.Ordinal))
                {
                    return true;
                }
            }

            return false;
        }
    }
}

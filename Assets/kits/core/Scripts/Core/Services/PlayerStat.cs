using System;
using System.Collections.Generic;

namespace GameKit.Core
{
    // 統計を列挙にせず Id の文字列にするのは、ゲームが Core を変えずにジャンルの統計 (頭への命中など) を足せるようにするため。
    // ここに置くのはどのジャンルにもある、プロフィールが項目として持つ数だけで、それ以外の Id はプロフィールが Id ごとに数える。
    public static class PlayerStat
    {
        public const string Kills = "kills";
        public const string Deaths = "deaths";
        public const string Assists = "assists";
        public const string MatchesPlayed = "matches-played";
        public const string MatchesWon = "matches-won";

        public static IReadOnlyList<string> Names { get; } = Array.AsReadOnly(new[]
        {
            Kills, Deaths, Assists, MatchesPlayed, MatchesWon,
        });

        public static bool IsBuiltIn(string stat)
        {
            foreach (var name in Names)
            {
                if (string.Equals(name, stat, StringComparison.Ordinal))
                {
                    return true;
                }
            }

            return false;
        }

        // ゲームが足した統計も通すよう、知っている Id かどうかは見ず、空だけを断る。
        public static string Require(string stat, string paramName)
        {
            return SpecLists.Id(stat, paramName);
        }

        public static bool Is(string stat, string expected)
        {
            return string.Equals(stat, expected, StringComparison.Ordinal);
        }
    }
}

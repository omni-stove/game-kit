using System;
using System.Collections.Generic;

namespace Shooter.Core
{
    // 種類を列挙にせずキーの文字列にするのは、ゲームが Core を変えずにダメージの種類を足せるようにするため。
    // キーをこれまでの列挙 (DamageKind) の名前と同じにするのは、ログの kind= の書き方を変えないため。
    public static class DamageKinds
    {
        // 落下・縮むエリア・Inspector の Kill のように撃った物の無いダメージを、どれかの種類に寄せずに見分けられるよう分けておく。
        public const string Other = "Other";
        public const string Bullet = "Bullet";
        public const string Explosion = "Explosion";
        public const string Melee = "Melee";

        // 倒れてきた建物の破片のように、撃った物でなく周りの物が当たったダメージ。帰属は壊した人に付けられる。
        public const string Environment = "Environment";
        public const string Charge = "Charge";

        // 燃焼などの状態異常のダメージ。Other に寄せないのは、撃った位置を持たなくても帰属 (かけた人) のあるダメージだと見分けられるようにするため。
        public const string StatusEffect = "StatusEffect";

        // 乗り物が人や物にぶつかったダメージ。Environment に寄せないのは、運転していた人に帰属し、轢かれたと見分けられるようにするため。
        public const string Vehicle = "Vehicle";

        // 息が切れたダメージ。Other に寄せないのは、Inspector の Kill や落下と分けて、溺れたと見分けられるようにするため。
        public const string Drowning = "Drowning";

        // 並びは列挙だった頃の数の順。種類を数で送る・保存するときはこの順の番号にし、前の数と同じにする。
        public static IReadOnlyList<string> Names { get; } = Array.AsReadOnly(new[]
        {
            Other, Bullet, Explosion, Melee, Environment, Charge, StatusEffect, Vehicle, Drowning,
        });

        public static bool IsKnown(string kind)
        {
            return NumberOf(kind) >= 0;
        }

        public static int NumberOf(string kind)
        {
            for (var i = 0; i < Names.Count; i++)
            {
                if (string.Equals(Names[i], kind, StringComparison.Ordinal))
                {
                    return i;
                }
            }

            return -1;
        }

        public static string FromNumber(int number)
        {
            if (number < 0 || number >= Names.Count)
            {
                throw new ArgumentOutOfRangeException(nameof(number), number, "number is not a damage kind sent as a number");
            }

            return Names[number];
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

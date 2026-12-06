using System;
using System.Collections.Generic;
using GameKit.Core;

namespace Brawler.Core
{
    public static class MoveJson
    {
        public const string StartersItem = "starters";
        public const string MovesItem = "moves";

        public const string LightItem = "light";
        public const string JumpAttackItem = "jumpAttack";
        public const string DashAttackItem = "dashAttack";
        public const string GrabItem = "grab";
        public const string SpecialItem = "special";

        public const string IdItem = "id";
        public const string StartupItem = "startup";
        public const string ActiveItem = "active";
        public const string RecoveryItem = "recovery";
        public const string BoxXItem = "boxX";
        public const string BoxYItem = "boxY";
        public const string BoxWidthItem = "boxWidth";
        public const string BoxHeightItem = "boxHeight";
        public const string DamageItem = "damage";
        public const string HitstunItem = "hitstun";
        public const string KnockbackItem = "knockback";
        public const string LaunchItem = "launch";
        public const string KnockdownItem = "knockdown";
        public const string HitStopItem = "hitStop";
        public const string NextItem = "next";
        public const string HealthCostItem = "healthCost";
        public const string AdvanceItem = "advance";
        public const string InvincibleItem = "invincible";

        private const string _kind = "brawler moves JSON";

        public static IReadOnlyList<string> ItemNames { get; } = new[] { StartersItem, MovesItem };

        public static IReadOnlyList<string> StarterItemNames { get; } = new[] { LightItem, JumpAttackItem, DashAttackItem, GrabItem, SpecialItem };

        public static IReadOnlyList<string> MoveItemNames { get; } = new[]
        {
            IdItem,
            StartupItem,
            ActiveItem,
            RecoveryItem,
            BoxXItem,
            BoxYItem,
            BoxWidthItem,
            BoxHeightItem,
            DamageItem,
            HitstunItem,
            KnockbackItem,
            LaunchItem,
            KnockdownItem,
            HitStopItem,
            NextItem,
            HealthCostItem,
            AdvanceItem,
            InvincibleItem,
            GrabItem,
        };

        // moves を書かなければ既定の技を使う。技の並びを書いたら starters の既定の Id もその中から引く。
        public static MoveCatalog Parse(string text, string sourceName)
        {
            return SpecJsonReader.Read(text, sourceName, _kind, ItemNames, fields =>
            {
                var moves = SpecJsonReader.ReadList(fields, MovesItem, MoveItemNames, ReadMove);
                var starters = fields.Object(StartersItem, StarterItemNames);
                if (moves == null && starters == null)
                {
                    return MoveCatalog.Default;
                }

                var list = moves ?? (IEnumerable<MoveSpec>)MoveCatalog.Default.Moves;
                var light = Starter(starters, LightItem, MoveCatalog.DefaultLightId);
                var jumpAttack = Starter(starters, JumpAttackItem, MoveCatalog.DefaultJumpAttackId);
                var dashAttack = Starter(starters, DashAttackItem, MoveCatalog.DefaultDashAttackId);
                var grab = Starter(starters, GrabItem, MoveCatalog.DefaultGrabId);
                var special = Starter(starters, SpecialItem, MoveCatalog.DefaultSpecialId);
                try
                {
                    return new MoveCatalog(list, light, jumpAttack, dashAttack, grab, special);
                }
                catch (ArgumentException e)
                {
                    throw fields.Rejected(ItemOf(e.ParamName), e.Message, e);
                }
            });
        }

        // 技の誤りで遊べなくならないよう、読めなければ既定の技で続け、理由を problems に 1 行残す (呼ぶ側がログに出す)。text が null なら見つからなかった。
        public static MoveCatalog Read(string text, string sourceName, ICollection<string> problems)
        {
            if (problems == null)
            {
                throw new ArgumentNullException(nameof(problems));
            }

            if (text == null)
            {
                problems.Add(Log.SourceMissing(sourceName ?? string.Empty));
                return MoveCatalog.Default;
            }

            try
            {
                return Parse(text, sourceName);
            }
            catch (TuningJsonException e)
            {
                problems.Add(Log.SourceRejected(e.Message));
                return MoveCatalog.Default;
            }
        }

        private static MoveSpec ReadMove(ServerDataJson.Fields entry)
        {
            return new MoveSpec(
                SpecJsonReader.RequireText(entry, IdItem),
                entry.ToInt(entry.ItemPath(StartupItem), entry.Require(StartupItem)),
                entry.ToInt(entry.ItemPath(ActiveItem), entry.Require(ActiveItem)),
                entry.ReadInt(RecoveryItem, 0),
                entry.ReadFloat(BoxXItem, 0f),
                entry.ReadFloat(BoxYItem, 0f),
                entry.ToFloat(entry.ItemPath(BoxWidthItem), entry.Require(BoxWidthItem)),
                entry.ToFloat(entry.ItemPath(BoxHeightItem), entry.Require(BoxHeightItem)),
                entry.ToInt(entry.ItemPath(DamageItem), entry.Require(DamageItem)),
                entry.ReadInt(HitstunItem, 0),
                entry.ReadFloat(KnockbackItem, 0f),
                entry.ReadFloat(LaunchItem, 0f),
                entry.ReadBool(KnockdownItem, false),
                entry.ReadString(HitStopItem, MoveSpec.DefaultHitStop),
                entry.ReadString(NextItem, null),
                entry.ReadInt(HealthCostItem, 0),
                entry.ReadFloat(AdvanceItem, 0f),
                entry.ReadInt(InvincibleItem, 0),
                entry.ReadBool(GrabItem, false));
        }

        private static string Starter(ServerDataJson.Fields starters, string name, string fallback)
        {
            return starters == null ? fallback : starters.ReadString(name, fallback);
        }

        // MoveCatalog は starters の項目名を引数名にして断るので、その項目を指す。starters を書かず既定の Id が無いときも同じ項目を指す。
        private static string ItemOf(string paramName)
        {
            foreach (var name in StarterItemNames)
            {
                if (string.Equals(name, paramName, StringComparison.Ordinal))
                {
                    return StartersItem + "." + name;
                }
            }

            return MovesItem;
        }
    }
}

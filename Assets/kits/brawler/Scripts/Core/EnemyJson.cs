using System;
using System.Collections.Generic;
using GameKit.Core;

namespace Brawler.Core
{
    public static class EnemyJson
    {
        public const string AttackersItem = "attackers";
        public const string WaitDistanceItem = "waitDistance";
        public const string SeparationRadiusItem = "separationRadius";
        public const string SeparationStrengthItem = "separationStrength";
        public const string EnemiesItem = "enemies";

        public const string IdItem = "id";
        public const string HealthItem = "health";
        public const string AttackItem = "attack";
        public const string SpeedScaleItem = "speedScale";
        public const string GrabbableItem = "grabbable";
        public const string ScoreItem = "score";
        public const string AttackIntervalItem = "attackInterval";
        public const string NameKeyItem = "nameKey";

        private const string _kind = "brawler enemies JSON";

        public static IReadOnlyList<string> ItemNames { get; } = new[]
        {
            AttackersItem, WaitDistanceItem, SeparationRadiusItem, SeparationStrengthItem, EnemiesItem,
        };

        public static IReadOnlyList<string> EnemyItemNames { get; } = new[]
        {
            IdItem, HealthItem, AttackItem, SpeedScaleItem, GrabbableItem, ScoreItem, AttackIntervalItem, NameKeyItem,
        };

        // enemies を書かなければ既定の種類を使う。
        public static EnemyCatalog Parse(string text, string sourceName)
        {
            return SpecJsonReader.Read(text, sourceName, _kind, ItemNames, fields =>
            {
                var enemies = SpecJsonReader.ReadList(fields, EnemiesItem, EnemyItemNames, ReadEnemy);
                return SpecJsonReader.Build(fields, ItemNames, () => new EnemyCatalog(
                    enemies ?? (IReadOnlyList<EnemySpec>)EnemyCatalog.Default.Enemies,
                    fields.ReadInt(AttackersItem, EnemyCatalog.DefaultAttackers),
                    fields.ReadFloat(WaitDistanceItem, EnemyCatalog.DefaultWaitDistance),
                    fields.ReadFloat(SeparationRadiusItem, EnemyCatalog.DefaultSeparationRadius),
                    fields.ReadFloat(SeparationStrengthItem, EnemyCatalog.DefaultSeparationStrength)));
            });
        }

        // 敵の誤りで遊べなくならないよう、読めなければ既定の敵で続け、理由を problems に 1 行残す (呼ぶ側がログに出す)。text が null なら見つからなかった。
        public static EnemyCatalog Read(string text, string sourceName, ICollection<string> problems)
        {
            if (problems == null)
            {
                throw new ArgumentNullException(nameof(problems));
            }

            if (text == null)
            {
                problems.Add(Log.SourceMissing(sourceName ?? string.Empty));
                return EnemyCatalog.Default;
            }

            try
            {
                return Parse(text, sourceName);
            }
            catch (TuningJsonException e)
            {
                problems.Add(Log.SourceRejected(e.Message));
                return EnemyCatalog.Default;
            }
        }

        private static EnemySpec ReadEnemy(ServerDataJson.Fields entry)
        {
            return new EnemySpec(
                SpecJsonReader.RequireText(entry, IdItem),
                entry.ReadInt(HealthItem, EnemySpec.DefaultHealth),
                entry.ReadString(AttackItem, EnemySpec.DefaultAttack),
                entry.ReadFloat(SpeedScaleItem, EnemySpec.DefaultSpeedScale),
                entry.ReadBool(GrabbableItem, EnemySpec.DefaultGrabbable),
                entry.ReadInt(ScoreItem, EnemySpec.DefaultScore),
                entry.ReadInt(AttackIntervalItem, EnemySpec.DefaultAttackInterval),
                entry.ReadString(NameKeyItem, null));
        }
    }
}

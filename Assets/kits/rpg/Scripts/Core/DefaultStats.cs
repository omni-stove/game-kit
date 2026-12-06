using GameKit.Core;

namespace Rpg.Core
{
    // stats.json が無いときに使うステータス。HP と MP の上限が無いとパーティを作れないので、core と違って空にしない。
    public static class DefaultStats
    {
        public const string MaxHp = "maxHp";
        public const string MaxMp = "maxMp";
        public const string Attack = "attack";
        public const string Defense = "defense";
        public const string Magic = "magic";
        public const string Speed = "speed";

        public static StatSheetSpec Spec { get; } = new StatSheetSpec(
            null,
            new[]
            {
                // HP の上限が 0 だと加えた時点で倒れているので、1 を下限にする。
                new StatSpec(MaxHp, 1f, 1f),
                new StatSpec(MaxMp, 0f, 0f),
                new StatSpec(Attack, 0f, 0f),
                new StatSpec(Defense, 0f, 0f),
                new StatSpec(Magic, 0f, 0f),
                new StatSpec(Speed, 0f, 0f),
            });
    }
}

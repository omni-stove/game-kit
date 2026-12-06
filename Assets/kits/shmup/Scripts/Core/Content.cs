using System;
using System.Globalization;

namespace Shmup.Core
{
    // 別々の JSON から読んだ遊びの値・弾幕・敵の種類・ステージを 1 つにまとめ、ファイルをまたぐ参照 (ステージの敵・敵の弾幕) を
    // 遊び始める前に確かめる。どれか 1 つの誤りでステージの途中から敵が出なくなるのを、読んだ時点で既定値に戻して避けるため。
    public sealed class Content
    {
        public Content(Spec spec, PatternCatalog patterns, EnemyCatalog enemies, StageSpec stage)
        {
            Spec = spec ?? throw new ArgumentNullException(nameof(spec));
            Patterns = patterns ?? throw new ArgumentNullException(nameof(patterns));
            Enemies = enemies ?? throw new ArgumentNullException(nameof(enemies));
            Stage = stage ?? throw new ArgumentNullException(nameof(stage));

            foreach (var kind in enemies.Kinds)
            {
                for (var i = 0; i < kind.Phases.Count; i++)
                {
                    var patternId = kind.Phases[i].PatternId;
                    if (patternId.Length > 0 && !patterns.Contains(patternId))
                    {
                        throw new ArgumentException(
                            "enemy '" + kind.Id + "' phase " + i.ToString(CultureInfo.InvariantCulture) + " fires pattern '" + patternId + "', which is not in the patterns", nameof(enemies));
                    }
                }
            }

            for (var i = 0; i < stage.Spawns.Count; i++)
            {
                var enemyId = stage.Spawns[i].EnemyId;
                if (!enemies.Contains(enemyId))
                {
                    throw new ArgumentException("stage spawn " + i.ToString(CultureInfo.InvariantCulture) + " places enemy '" + enemyId + "', which is not in the enemies", nameof(stage));
                }
            }

            if (!enemies.Contains(stage.Boss.EnemyId))
            {
                throw new ArgumentException("the stage boss is enemy '" + stage.Boss.EnemyId + "', which is not in the enemies", nameof(stage));
            }
        }

        public static Content Default { get; } = new Content(Spec.Default, PatternCatalog.Default, EnemyCatalog.Default, StageSpec.Default);

        public Spec Spec { get; }

        public PatternCatalog Patterns { get; }

        public EnemyCatalog Enemies { get; }

        public StageSpec Stage { get; }
    }
}

using System;
using GameKit.World;

namespace Action3D.Core
{
    // 別々の JSON から読んだ調整値・敵の種類・ステージを 1 つにまとめ、ファイルをまたぐ参照 (置いた敵の種類・扉や星と始めの位置の重なり) を
    // 遊び始める前に確かめる。どれか 1 つの誤りで途中から進めなくなるのを、読んだ時点で既定値に戻して避けるため。
    public sealed class Content
    {
        public Content(Spec spec, EnemyCatalog enemies, WorldSpec world)
        {
            Spec = spec ?? throw new ArgumentNullException(nameof(spec));
            Enemies = enemies ?? throw new ArgumentNullException(nameof(enemies));
            World = world ?? throw new ArgumentNullException(nameof(world));

            foreach (var stage in world.Stages)
            {
                foreach (var enemy in stage.Enemies)
                {
                    if (!enemies.Contains(enemy.Kind))
                    {
                        throw new ArgumentException("stage '" + stage.Id + "' places enemy kind '" + enemy.Kind + "', which is not in the enemies", nameof(world));
                    }
                }

                // 始めの位置が開いた扉に重なると、ステージに入ったその刻みでまた扉をくぐる。閉じた扉に重なると、壁にめり込んで動けなくなる。
                var body = Aabb3.FromFeet(stage.Start, spec.BodyRadius, spec.BodyHeight);
                foreach (var door in stage.Doors)
                {
                    if (body.Overlaps(door.Area))
                    {
                        throw new ArgumentException("stage '" + stage.Id + "' starts the player inside door '" + door.Id + "'", nameof(world));
                    }
                }

                // 始めの位置が星に重なると、ステージに入ったその刻みで星を取ってハブへ戻され、ステージを遊べない。
                foreach (var star in stage.Stars)
                {
                    if (body.Overlaps(star.Area(spec.PickupRadius)))
                    {
                        throw new ArgumentException("stage '" + stage.Id + "' starts the player on star '" + star.Id + "'", nameof(world));
                    }
                }
            }
        }

        public static Content Default { get; } = new Content(Spec.Default, EnemyCatalog.Default, WorldSpec.Default);

        public Spec Spec { get; }

        public EnemyCatalog Enemies { get; }

        public WorldSpec World { get; }
    }
}

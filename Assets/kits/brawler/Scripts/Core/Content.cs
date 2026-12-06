using System;

namespace Brawler.Core
{
    // ファイルをまたぐ Id (敵の技・波の敵の種類) は、遊んでいる途中で見つからず止まらないよう、ここでそろって読めるかを確かめる。
    public sealed class Content
    {
        public Content(Tuning tuning, MoveCatalog moves, EnemyCatalog enemies, StageCatalog stages)
        {
            Tuning = tuning ?? throw new ArgumentNullException(nameof(tuning));
            Moves = moves ?? throw new ArgumentNullException(nameof(moves));
            Enemies = enemies ?? throw new ArgumentNullException(nameof(enemies));
            Stages = stages ?? throw new ArgumentNullException(nameof(stages));

            foreach (var enemy in enemies.Enemies)
            {
                var move = moves.Find(enemy.Attack);
                if (move == null)
                {
                    throw new ArgumentException("enemy '" + enemy.Id + "' attacks with '" + enemy.Attack + "', which is not among the moves", nameof(enemies));
                }

                if (move.Grab)
                {
                    throw new ArgumentException("enemy '" + enemy.Id + "' attacks with the grab '" + enemy.Attack + "'", nameof(enemies));
                }
            }

            foreach (var stage in stages.Stages)
            {
                foreach (var section in stage.Sections)
                {
                    foreach (var wave in section.Waves)
                    {
                        foreach (var spawn in wave.Enemies)
                        {
                            if (enemies.Find(spawn.Enemy) == null)
                            {
                                throw new ArgumentException(
                                    "stage '" + stage.Id + "' section '" + section.Id + "' sends '" + spawn.Enemy + "', which is not among the enemies", nameof(stages));
                            }
                        }
                    }
                }
            }
        }

        public static Content Default { get; } = new Content(Tuning.Default, MoveCatalog.Default, EnemyCatalog.Default, StageCatalog.Default);

        public Tuning Tuning { get; }

        public MoveCatalog Moves { get; }

        public EnemyCatalog Enemies { get; }

        public StageCatalog Stages { get; }
    }
}

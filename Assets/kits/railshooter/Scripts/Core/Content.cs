using System;

namespace RailShooter.Core
{
    public sealed class Content
    {
        // ステージが引く道筋・敵・ボスが全部あるかを、遊び始める前にここで確かめる。
        public Content(Spec spec, PathCatalog paths, EnemyCatalog enemies, StageCatalog stages)
        {
            Spec = spec ?? throw new ArgumentNullException(nameof(spec));
            Paths = paths ?? throw new ArgumentNullException(nameof(paths));
            Enemies = enemies ?? throw new ArgumentNullException(nameof(enemies));
            Stages = stages ?? throw new ArgumentNullException(nameof(stages));

            foreach (var stage in stages.Stages)
            {
                if (!paths.Contains(stage.PathId))
                {
                    throw new ArgumentException("stage '" + stage.Id + "' flies path '" + stage.PathId + "', which is not a path", nameof(stages));
                }

                stage.CheckAgainst(enemies, nameof(stages));
                stage.CheckAgainst(paths.Find(stage.PathId), nameof(stages));
            }
        }

        public static Content Default { get; } = new Content(Spec.Default, PathCatalog.Default, EnemyCatalog.Default, StageCatalog.Default);

        public Spec Spec { get; }

        public PathCatalog Paths { get; }

        public EnemyCatalog Enemies { get; }

        public StageCatalog Stages { get; }

        public Game NewGame(string stageId)
        {
            var stage = Stages.Find(stageId);
            return new Game(Spec, Paths.Find(stage.PathId), stage, Enemies);
        }
    }
}

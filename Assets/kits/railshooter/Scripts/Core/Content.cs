using System;

namespace RailShooter.Core
{
    public sealed class Content
    {
        public Content(Spec spec, PathCatalog paths)
        {
            Spec = spec ?? throw new ArgumentNullException(nameof(spec));
            Paths = paths ?? throw new ArgumentNullException(nameof(paths));
        }

        public static Content Default { get; } = new Content(Spec.Default, PathCatalog.Default);

        public Spec Spec { get; }

        public PathCatalog Paths { get; }

        public Game NewGame(string pathId)
        {
            return new Game(Spec, Paths.Find(pathId));
        }
    }
}

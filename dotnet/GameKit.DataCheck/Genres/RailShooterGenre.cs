using System.Collections.Generic;
using RailShooterKit = RailShooter.Core;

namespace GameKit.DataCheck
{
    public sealed class RailShooterGenre : Genre
    {
        private static readonly string[] _files = { "tuning", "paths", "enemies", "stages", "view" };
        private static readonly string[] _unchecked = { KitReaders.InputActionsFile };

        public RailShooterGenre()
            : base("railshooter", "RailShooter", RailShooterKit.Log.Tag, _files, _unchecked)
        {
        }

        public override void Read(DataFolder folder, ICollection<string> problems)
        {
            _ = RailShooterKit.ContentJson.Read(folder.Source("tuning"), folder.Source("paths"), folder.Source("enemies"), folder.Source("stages"), problems);
            _ = RailShooterKit.ViewJson.Read(folder.Source("view"), problems);
        }
    }
}

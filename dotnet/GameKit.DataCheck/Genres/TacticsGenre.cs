using System.Collections.Generic;
using TacticsKit = Tactics.Core;

namespace GameKit.DataCheck
{
    public sealed class TacticsGenre : Genre
    {
        private static readonly string[] _files = { "rules", "terrain", "units", "ai", "map" };
        private static readonly string[] _unchecked = { KitReaders.InputActionsFile };

        public TacticsGenre()
            : base("tactics", "Tactics", TacticsKit.Log.Tag, _files, _unchecked)
        {
        }

        public override void Read(DataFolder folder, ICollection<string> problems)
        {
            _ = TacticsKit.ContentJson.Read(
                folder.Source("rules"), folder.Source("terrain"), folder.Source("units"), folder.Source("ai"), folder.Source("map"), problems);
        }
    }
}

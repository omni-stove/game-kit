using System.Collections.Generic;
using BrawlerKit = Brawler.Core;

namespace GameKit.DataCheck
{
    public sealed class BrawlerGenre : Genre
    {
        private static readonly string[] _files = { "tuning", "moves", "enemies", "stages", "view" };
        private static readonly string[] _unchecked = { KitReaders.InputActionsFile };

        public BrawlerGenre()
            : base("brawler", "Brawler", BrawlerKit.Log.Tag, _files, _unchecked)
        {
        }

        public override void Read(DataFolder folder, ICollection<string> problems)
        {
            _ = BrawlerKit.ContentJson.Read(folder.Source("tuning"), folder.Source("moves"), folder.Source("enemies"), folder.Source("stages"), problems);
            var view = folder.Source("view");
            _ = BrawlerKit.ViewJson.Read(view.Text, view.Name, problems);
        }
    }
}

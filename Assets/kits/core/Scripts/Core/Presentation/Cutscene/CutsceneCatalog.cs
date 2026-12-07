using System;
using System.Collections.Generic;

namespace GameKit.Core
{
    public sealed class CutsceneCatalog
    {
        // カットは目印を置いたシーンがあって初めて撮れるので、キットは空の一覧を既定にする。
        public static CutsceneCatalog Empty { get; } = new CutsceneCatalog(Array.Empty<CutsceneSpec>());

        private readonly Dictionary<string, CutsceneSpec> _byId;

        public CutsceneCatalog(IReadOnlyList<CutsceneSpec> cutscenes)
        {
            if (cutscenes == null)
            {
                throw new ArgumentNullException(nameof(cutscenes));
            }

            var copy = SpecLists.UniqueById(cutscenes, c => c.Id, nameof(cutscenes));
            _byId = new Dictionary<string, CutsceneSpec>(copy.Length, StringComparer.Ordinal);
            foreach (var cutscene in copy)
            {
                _byId.Add(cutscene.Id, cutscene);
            }

            Cutscenes = Array.AsReadOnly(copy);
        }

        // 書いた順。
        public IReadOnlyList<CutsceneSpec> Cutscenes { get; }

        public int Count => Cutscenes.Count;

        // 無ければ null。
        public CutsceneSpec Find(string id)
        {
            return TryGet(id, out var spec) ? spec : null;
        }

        public bool TryGet(string id, out CutsceneSpec spec)
        {
            if (id == null)
            {
                spec = null;
                return false;
            }

            return _byId.TryGetValue(id, out spec);
        }

        public bool Contains(string id)
        {
            return TryGet(id, out _);
        }
    }
}

using System;
using System.Collections.Generic;

namespace GameKit.Meshes
{
    public sealed class MeshLodResult
    {
        private readonly MeshLod[] _levels;

        public MeshLodResult(IReadOnlyList<MeshLod> levels, string failure)
        {
            if (levels == null)
            {
                throw new ArgumentNullException(nameof(levels));
            }

            if (levels.Count == 0)
            {
                throw new ArgumentException("needs at least the source level", nameof(levels));
            }

            _levels = new MeshLod[levels.Count];
            for (var i = 0; i < levels.Count; i++)
            {
                _levels[i] = levels[i] ?? throw new ArgumentException("a level is null", nameof(levels));
            }

            Failure = failure;
        }

        // 0 が元のメッシュ。meshopt が使えなかったときは、元のメッシュそのもの 1 つだけになる。
        public IReadOnlyList<MeshLod> Levels => _levels;

        // meshopt が使えなかった理由と入れ方。使えたなら null。
        public string Failure { get; }

        public bool Simplified => Failure == null;
    }
}

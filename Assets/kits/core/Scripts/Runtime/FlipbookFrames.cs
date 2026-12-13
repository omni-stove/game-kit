using System;
using System.Collections.Generic;
using GameKit.Core;
using UnityEngine;

namespace GameKit.Runtime
{
    // クリップの Id と、そのコマの絵の組。クリップは名前でなく data の Id で引く。
    [Serializable]
    public sealed class FlipbookFrames
    {
        [SerializeField, Tooltip("flipbook の JSON の clips[].id。JSON に無い Id は既定の速さで繰り返す")]
        private string _clipId;

        [SerializeField, Tooltip("並べた順に出すコマの絵。空ならこのクリップでは絵を替えない")]
        private Sprite[] _sprites = Array.Empty<Sprite>();

        public FlipbookFrames()
        {
        }

        public FlipbookFrames(string clipId, IReadOnlyList<Sprite> sprites)
        {
            _clipId = SpecLists.Id(clipId, nameof(clipId));
            if (sprites == null)
            {
                throw new ArgumentNullException(nameof(sprites));
            }

            _sprites = new Sprite[sprites.Count];
            for (var i = 0; i < _sprites.Length; i++)
            {
                _sprites[i] = sprites[i];
            }
        }

        public string ClipId => SpecGuard.ReferenceId(_clipId);

        public IReadOnlyList<Sprite> Sprites => _sprites ?? Array.Empty<Sprite>();
    }
}

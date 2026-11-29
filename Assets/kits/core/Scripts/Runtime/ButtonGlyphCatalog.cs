using System;
using System.Collections.Generic;
using GameKit.Core;
using UnityEngine;

namespace GameKit.Runtime
{
    [CreateAssetMenu(fileName = "ButtonGlyphCatalog", menuName = "Game Kit/Button Glyph Catalog")]
    public sealed class ButtonGlyphCatalog : ScriptableObject
    {
        public const string CatalogName = "ButtonGlyph";

        public static readonly string ResourcePath = CatalogResourcePath.For(CatalogName);

        [SerializeField, Tooltip("ボタン表示の JSON の key と絵の組")]
        private List<Entry> _glyphs = new List<Entry>();

        public IReadOnlyList<Entry> Glyphs => _glyphs ??= new List<Entry>();

        public static ButtonGlyphCatalog Load(Func<ButtonGlyphCatalog> fromContent)
        {
            return CatalogLoader.Load(fromContent, ResourcePath);
        }

        // JSON のキーと同じく、綴りの違いを別の絵として扱わず見つからないことにするため、大文字小文字まで合わせて引く。
        public Sprite Find(string key)
        {
            if (string.IsNullOrEmpty(key))
            {
                return null;
            }

            foreach (var entry in Glyphs)
            {
                if (entry != null && entry.Glyph != null && string.Equals(entry.Key, key, StringComparison.Ordinal))
                {
                    return entry.Glyph;
                }
            }

            return null;
        }

        public Sprite Find(ButtonGlyphResult result)
        {
            return result.IsFound ? Find(result.Key) : null;
        }

        public void Add(string key, Sprite glyph)
        {
            _glyphs ??= new List<Entry>();
            _glyphs.Add(new Entry { Key = key, Glyph = glyph });
        }

        [Serializable]
        public sealed class Entry
        {
            [SerializeField, Tooltip("ボタン表示の JSON の key")]
            private string _key;

            [SerializeField]
            private Sprite _glyph;

            public string Key
            {
                get => _key;
                set => _key = value;
            }

            public Sprite Glyph
            {
                get => _glyph;
                set => _glyph = value;
            }
        }
    }
}

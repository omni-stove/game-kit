using System;
using System.Collections.Generic;

namespace Platformer.Core
{
    // 持っている能力を Id の文字列で持つ。能力を足すのに型を増やさずに済むよう、enum ではなく Id にする。
    public sealed class AbilitySet
    {
        public const string WallJump = "wall-jump";
        public const string DoubleJump = "double-jump";
        public const string Dash = "dash";

        private readonly HashSet<string> _ids = new HashSet<string>(StringComparer.Ordinal);

        public AbilitySet()
        {
        }

        public AbilitySet(IEnumerable<string> ids)
        {
            if (ids == null)
            {
                throw new ArgumentNullException(nameof(ids));
            }

            foreach (var id in ids)
            {
                Add(id);
            }
        }

        public int Count => _ids.Count;

        public IEnumerable<string> Ids => _ids;

        // 足せたら true。前から持っていたら false で、拾い直しで「新しく手に入れた」と知らせないのに使う。
        public bool Add(string id)
        {
            return _ids.Add(Normalize(id));
        }

        public bool Remove(string id)
        {
            return _ids.Remove(Normalize(id));
        }

        public void Clear()
        {
            _ids.Clear();
        }

        public bool Has(string id)
        {
            return !string.IsNullOrWhiteSpace(id) && _ids.Contains(id.Trim());
        }

        private static string Normalize(string id)
        {
            if (string.IsNullOrWhiteSpace(id))
            {
                throw new ArgumentException("an ability id must not be empty", nameof(id));
            }

            return id.Trim();
        }
    }
}

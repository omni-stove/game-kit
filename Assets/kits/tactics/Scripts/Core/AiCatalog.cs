using System;
using System.Collections.Generic;
using GameKit.Core;

namespace Tactics.Core
{
    public sealed class AiCatalog
    {
        public const string AggressiveId = "aggressive";
        public const string DefensiveId = "defensive";

        private readonly IdTable<AiSpec> _table;

        public static readonly AiCatalog Default = new AiCatalog(new[]
        {
            new AiSpec(AggressiveId, damageWeight: 1f, killWeight: 10f, dangerWeight: 0.2f, approachWeight: 1f, waitUntilInRange: false),
            new AiSpec(DefensiveId, damageWeight: 1f, killWeight: 8f, dangerWeight: 1.5f, approachWeight: 0.3f, waitUntilInRange: true),
        });

        // 空の一覧も受ける。種類が使う AI が無いことは、ファイルをまたいで Content が断る。
        public AiCatalog(IEnumerable<AiSpec> profiles)
        {
            if (profiles == null)
            {
                throw new ArgumentNullException(nameof(profiles));
            }

            _table = new IdTable<AiSpec>(new List<AiSpec>(profiles), profile => profile.Id, "ai profiles", allowEmpty: true);
        }

        public IReadOnlyList<AiSpec> Profiles => _table.Items;

        public bool Contains(string id)
        {
            return _table.Contains(id);
        }

        public AiSpec Find(string id)
        {
            return _table.Find(id);
        }
    }
}

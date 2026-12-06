using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using GameKit.Core;

namespace RailShooter.Core
{
    // 道筋の終わりで戦うボス。ボスの中心は道筋の終わりの Distance 先に据わり、自機はその周りを OrbitSpeed で回る。
    // 引数名を JSON の項目名と同じにするのは、SpecJsonReader が断った引数名からどの項目の誤りかを示すため。
    public sealed class BossKind
    {
        public const float DefaultDistance = 40f;
        public const float DefaultOrbitSpeed = 12f;

        public BossKind(
            string id,
            IEnumerable<BossPartKind> parts,
            float distance = DefaultDistance,
            float orbitSpeed = DefaultOrbitSpeed,
            string nameKey = null,
            string visualId = null)
        {
            if (string.IsNullOrWhiteSpace(id))
            {
                throw new ArgumentException("id must not be empty", nameof(id));
            }

            if (parts == null)
            {
                throw new ArgumentNullException(nameof(parts));
            }

            Id = id.Trim();
            var list = new List<BossPartKind>();
            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (var part in parts)
            {
                if (part == null)
                {
                    throw new ArgumentException("parts must not contain null", nameof(parts));
                }

                if (!ids.Add(part.Id))
                {
                    throw new ArgumentException("part id '" + part.Id + "' is used by more than one part", nameof(parts));
                }

                list.Add(part);
            }

            // 部位が無いと壊すものが無く、倒せないボスになるため断る。
            if (list.Count == 0)
            {
                throw new ArgumentException("parts must have at least one part, or the boss can never be beaten", nameof(parts));
            }

            Parts = new ReadOnlyCollection<BossPartKind>(list);
            Distance = SpecGuard.PositiveFinite(distance, nameof(distance));
            OrbitSpeed = SpecGuard.NonNegativeFinite(orbitSpeed, nameof(orbitSpeed));
            NameKey = SpecGuard.NameKey(nameKey);
            VisualId = SpecGuard.ReferenceId(visualId);
        }

        public string Id { get; }

        public IReadOnlyList<BossPartKind> Parts { get; }

        public float Distance { get; }

        // 自機が回る円の上の速さ。0 なら回らずに道筋の終わりに留まる。
        public float OrbitSpeed { get; }

        public string NameKey { get; }

        public string VisualId { get; }
    }
}

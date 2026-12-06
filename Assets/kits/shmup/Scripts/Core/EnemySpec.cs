using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using GameKit.Core;

namespace Shmup.Core
{
    // 敵の種類。道筋を speed で進み、段 (phases) を順に削られ、最後の段を削り切られると score 点を渡して消える。
    // 名前と見た目は表示の型を持たず、キーの文字列 (nameKey, visualId) で引かせる。
    // 引数名を JSON の項目名と同じにするのは、SpecJsonReader が断った引数名からどの項目の誤りかを示すため。
    public sealed class EnemySpec
    {
        public const float DefaultRadius = 10f;
        public const float DefaultSpeed = 80f;
        public const int DefaultScore = 100;

        public EnemySpec(
            string id,
            IEnumerable<PhaseSpec> phases,
            string nameKey = null,
            string visualId = null,
            float radius = DefaultRadius,
            float speed = DefaultSpeed,
            int score = DefaultScore)
        {
            Id = SpecGuard.ReferenceId(id);
            if (Id.Length == 0)
            {
                throw new ArgumentException("id must not be empty", nameof(id));
            }

            if (phases == null)
            {
                throw new ArgumentNullException(nameof(phases));
            }

            var list = new List<PhaseSpec>();
            foreach (var phase in phases)
            {
                if (phase == null)
                {
                    throw new ArgumentException("phases must not contain null", nameof(phases));
                }

                list.Add(phase);
            }

            if (list.Count == 0)
            {
                throw new ArgumentException("an enemy needs at least one phase", nameof(phases));
            }

            Phases = new ReadOnlyCollection<PhaseSpec>(list);
            NameKey = SpecGuard.NameKey(nameKey);
            VisualId = SpecGuard.ReferenceId(visualId);
            Radius = SpecGuard.PositiveFinite(radius, nameof(radius));
            Speed = SpecGuard.PositiveFinite(speed, nameof(speed));
            Score = SpecGuard.NonNegative(score, nameof(score));
        }

        public string Id { get; }

        public IReadOnlyList<PhaseSpec> Phases { get; }

        public string NameKey { get; }

        public string VisualId { get; }

        public float Radius { get; }

        public float Speed { get; }

        public int Score { get; }
    }
}

using System;
using System.Collections.Generic;
using GameKit.Core;

namespace Rpg.Core
{
    // route を書かなければその場に立つ。書けば 1 歩ずつ順に歩き、最後まで行くと最初に戻る。
    public sealed class FieldNpcSpec
    {
        public const float DefaultStepSeconds = 0.5f;

        public FieldNpcSpec(
            string id,
            int x,
            int y,
            FieldDirection facing = FieldDirection.Down,
            string scriptId = null,
            IReadOnlyList<FieldDirection> route = null,
            float stepSeconds = DefaultStepSeconds,
            string nameKey = null,
            string visualId = null)
        {
            Id = SpecLists.Id(id, nameof(id));
            X = x;
            Y = y;
            Facing = SpecGuard.Defined(facing, nameof(facing));
            ScriptId = SpecGuard.ReferenceId(scriptId);

            var copy = new FieldDirection[route?.Count ?? 0];
            for (var i = 0; i < copy.Length; i++)
            {
                copy[i] = SpecGuard.Defined(route[i], nameof(route));
            }

            Route = Array.AsReadOnly(copy);
            StepSeconds = SpecGuard.PositiveFinite(stepSeconds, nameof(stepSeconds));
            NameKey = SpecGuard.NameKey(nameKey);
            VisualId = SpecGuard.ReferenceId(visualId);
        }

        public string Id { get; }

        public int X { get; }

        public int Y { get; }

        public FieldDirection Facing { get; }

        // 空なら話しかけても振り向くだけ
        public string ScriptId { get; }

        public IReadOnlyList<FieldDirection> Route { get; }

        public float StepSeconds { get; }

        public string NameKey { get; }

        public string VisualId { get; }
    }
}

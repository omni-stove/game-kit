using System;
using GameKit.Core;

namespace Rpg.Core
{
    // 看板や罠のように、調べるか踏むかでイベントを流す物。
    public sealed class FieldThingSpec
    {
        public const FieldTrigger DefaultTrigger = FieldTrigger.Check;
        public const bool DefaultSolid = false;

        public FieldThingSpec(string id, int x, int y, string scriptId, FieldTrigger trigger = DefaultTrigger, bool solid = DefaultSolid, string visualId = null)
        {
            Id = SpecLists.Id(id, nameof(id));
            X = x;
            Y = y;
            ScriptId = SpecLists.Id(scriptId, nameof(scriptId));
            Trigger = SpecGuard.Defined(trigger, nameof(trigger));

            // 通れない物は踏めないので、踏んで流すイベントが流れないまま残る。
            if (solid && trigger == FieldTrigger.Step)
            {
                throw new ArgumentException("thing '" + Id + "' is solid, so it can never be stepped on to run its event", nameof(solid));
            }

            Solid = solid;
            VisualId = SpecGuard.ReferenceId(visualId);
        }

        public string Id { get; }

        public int X { get; }

        public int Y { get; }

        public string ScriptId { get; }

        public FieldTrigger Trigger { get; }

        public bool Solid { get; }

        public string VisualId { get; }
    }
}

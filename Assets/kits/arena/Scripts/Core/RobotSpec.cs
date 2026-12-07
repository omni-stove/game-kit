using System;
using GameKit.Core;

namespace Arena.Core
{
    // 組んだ機体 1 体。名前と思考は表示の文や型を持たず、キーの文字列 (nameKey・behaviorId) で引かせる。
    public sealed class RobotSpec
    {
        public RobotSpec(string id, string nameKey, Loadout loadout, string behaviorId = null)
        {
            Id = SpecGuard.ReferenceId(id);
            if (Id.Length == 0)
            {
                throw new ArgumentException("id must not be empty", nameof(id));
            }

            NameKey = SpecGuard.NameKey(nameKey);
            Loadout = loadout ?? throw new ArgumentNullException(nameof(loadout));

            // 思考を書かなければ既定の木を使う。behaviorId の無い前からの robots.json を、書き足しなしで読めるようにするため。
            var behavior = SpecGuard.ReferenceId(behaviorId);
            BehaviorId = behavior.Length == 0 ? LockOnBrain.DefaultTreeId : behavior;
        }

        public string Id { get; }

        public string NameKey { get; }

        public Loadout Loadout { get; }

        // behaviors.json の木の id。AI が動かすときに使う。
        public string BehaviorId { get; }
    }
}

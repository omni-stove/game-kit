using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using GameKit.Core;

namespace GameKit.Samples.Arena.Core
{
    // 組んだ機体 1 体。名前と思考は表示の文や型を持たず、キーの文字列 (nameKey・behaviorId) で引かせる。
    // 組 (equipped) は枠の id とパーツの id の組で持ち、パーツの表で組めるかは Content が確かめる。
    public sealed class RobotSpec
    {
        public RobotSpec(string id, string nameKey, IEnumerable<EquippedItem> equipped, string behaviorId = null)
        {
            Id = SpecGuard.ReferenceId(id);
            if (Id.Length == 0)
            {
                throw new ArgumentException("id must not be empty", nameof(id));
            }

            NameKey = SpecGuard.NameKey(nameKey);
            if (equipped == null)
            {
                throw new ArgumentNullException(nameof(equipped));
            }

            var list = new List<EquippedItem>();
            foreach (var entry in equipped)
            {
                list.Add(entry ?? throw new ArgumentException("equipped must not contain null", nameof(equipped)));
            }

            Equipped = new ReadOnlyCollection<EquippedItem>(list);

            // 思考を書かなければ既定の木を使う。behaviorId の無い前からの robots.json を、書き足しなしで読めるようにするため。
            var behavior = SpecGuard.ReferenceId(behaviorId);
            BehaviorId = behavior.Length == 0 ? LockOnBrain.DefaultTreeId : behavior;
        }

        public string Id { get; }

        public string NameKey { get; }

        public IReadOnlyList<EquippedItem> Equipped { get; }

        // behaviors.json の木の id。AI が動かすときに使う。
        public string BehaviorId { get; }
    }
}

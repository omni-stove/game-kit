using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using GameKit.Core;

namespace Platformer.Core
{
    // セーブ地点で残す進み具合。負けたらこの部屋のこのセーブ地点に、この能力と取った取得物で戻る。
    public sealed class Progress
    {
        public Progress(string room, string savePoint, IEnumerable<string> abilities, IEnumerable<string> taken)
        {
            Room = SpecGuard.RequiredReferenceId(room, nameof(room));
            SavePoint = SpecGuard.RequiredReferenceId(savePoint, nameof(savePoint));
            Abilities = Sorted(abilities, nameof(abilities));
            Taken = Sorted(taken, nameof(taken));
        }

        public string Room { get; }

        public string SavePoint { get; }

        public IReadOnlyList<string> Abilities { get; }

        // 取った取得物の Id。戻った後もこの取得物は置かれない。
        public IReadOnlyList<string> Taken { get; }

        // 並べ直すのは、同じ進み具合からいつも同じセーブの文が書かれるようにするため。HashSet の並びは足した順に頼れない。
        private static ReadOnlyCollection<string> Sorted(IEnumerable<string> ids, string paramName)
        {
            if (ids == null)
            {
                throw new ArgumentNullException(paramName);
            }

            var set = new SortedSet<string>(StringComparer.Ordinal);
            foreach (var id in ids)
            {
                set.Add(SpecGuard.RequiredReferenceId(id, paramName));
            }

            return new ReadOnlyCollection<string>(new List<string>(set));
        }
    }
}

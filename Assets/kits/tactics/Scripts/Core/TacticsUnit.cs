using System;
using GameKit.Core;

namespace Tactics.Core
{
    // 実行中の 1 体。動かすのは TacticsGame だけにし、表示や AI からは読むだけにする。規則を通らずにマスや行動済みが書き換わらないようにするため。
    public sealed class TacticsUnit
    {
        public TacticsUnit(int index, TacticsUnitSpec kind, TacticsTeam team, TacticsCell cell)
        {
            if (index < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(index), index, "index must not be negative");
            }

            Index = index;
            Kind = kind ?? throw new ArgumentNullException(nameof(kind));
            Team = SpecGuard.Defined(team, nameof(team));
            Cell = cell;
            OriginCell = cell;
            Health = new Health(kind.MaxHealth);
        }

        public int Index { get; }

        public TacticsUnitSpec Kind { get; }

        public TacticsTeam Team { get; }

        public TacticsCell Cell { get; private set; }

        public Health Health { get; }

        public bool HasMoved { get; private set; }

        public bool HasActed { get; private set; }

        // 自分の陣営のフェーズが始まったときのマス。移動の取り消しで戻る先。
        public TacticsCell OriginCell { get; private set; }

        public bool IsDead => Health.IsDead;

        internal void BeginPhase()
        {
            HasMoved = false;
            HasActed = false;
            OriginCell = Cell;
        }

        internal void MoveTo(TacticsCell cell)
        {
            Cell = cell;
            HasMoved = true;
        }

        internal void ReturnToOrigin()
        {
            Cell = OriginCell;
            HasMoved = false;
        }

        internal void FinishAction()
        {
            HasMoved = true;
            HasActed = true;
        }
    }
}

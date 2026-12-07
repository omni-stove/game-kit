using System;
using GameKit.Core;
using GameKit.Navigation;

namespace Tactics.Core
{
    // 実行中の 1 体。動かすのは Game だけにし、表示や AI からは読むだけにする。規則を通らずにマスや行動済みが書き換わらないようにするため。
    public sealed class Unit
    {
        public Unit(int index, UnitSpec kind, Faction team, Cell cell)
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

        public UnitSpec Kind { get; }

        public Faction Team { get; }

        public Cell Cell { get; private set; }

        public Health Health { get; }

        public bool HasMoved { get; private set; }

        public bool HasActed { get; private set; }

        // 自分の陣営のフェーズが始まったときのマス。移動の取り消しで戻る先。
        public Cell OriginCell { get; private set; }

        public bool IsDead => Health.IsDead;

        internal void BeginPhase()
        {
            HasMoved = false;
            HasActed = false;
            OriginCell = Cell;
        }

        internal void MoveTo(Cell cell)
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

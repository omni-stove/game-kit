using System.Collections.Generic;
using System.Numerics;

namespace Rts.Core
{
    public sealed class Unit
    {
        private readonly List<Order> _orders = new List<Order>();

        internal Unit(int id, UnitSpec spec, string factionId, Vector2 position)
        {
            Id = id;
            Spec = spec;
            FactionId = factionId;
            Position = position;
            Health = spec.MaxHealth;
        }

        // 試合の中で一意の Id。ユニット・建物・資源の置き場で 1 つの数の並びを分け合う。
        public int Id { get; }

        public UnitSpec Spec { get; }

        public string TypeId => Spec.Id;

        public string FactionId { get; }

        // マスの幅を 1 とする座標。動かすのは命令の種類と仕組みで、Game は置いたときの位置しか決めない。
        public Vector2 Position { get; set; }

        public int Health { get; internal set; }

        public bool Alive => Health > 0;

        public IReadOnlyList<Order> Orders => _orders;

        public Order CurrentOrder => _orders.Count == 0 ? null : _orders[0];

        // 先頭の命令をこなした刻みの数。命令が替わると 0 に戻る。
        public int OrderTicks { get; internal set; }

        // 先頭の命令の種類が刻みをまたいで持つ値 (たどる道など)。命令が替わると null に戻る。
        public object OrderState { get; set; }

        internal void ReplaceOrders(Order order)
        {
            _orders.Clear();
            _orders.Add(order);
            ResetProgress();
        }

        internal void QueueOrder(Order order)
        {
            _orders.Add(order);
            if (_orders.Count == 1)
            {
                ResetProgress();
            }
        }

        internal void FinishOrder()
        {
            _orders.RemoveAt(0);
            ResetProgress();
        }

        internal void ClearOrders()
        {
            _orders.Clear();
            ResetProgress();
        }

        private void ResetProgress()
        {
            OrderTicks = 0;
            OrderState = null;
        }
    }
}

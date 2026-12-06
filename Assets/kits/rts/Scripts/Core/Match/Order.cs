using GameKit.Core;

namespace Rts.Core
{
    // ユニットに与える命令の 1 つ。kindId は OrderKinds に登録した種類の Id。
    // typeId は建てる建物や作るユニットのように、種類が相手とは別に要る Id を入れる。
    // 1 つの命令を複数のユニットの列に入れて共有するので、こなした刻みなどの進み具合は Unit が持つ。
    public sealed class Order
    {
        public Order(string kindId, OrderTarget target = default, string typeId = null)
        {
            KindId = SpecLists.Id(kindId, nameof(kindId));
            Target = target;
            TypeId = SpecGuard.ReferenceId(typeId);
        }

        public string KindId { get; }

        public OrderTarget Target { get; }

        public string TypeId { get; }
    }

    public enum OrderStatus
    {
        Running,
        Done,
        Failed,
    }
}

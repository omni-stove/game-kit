namespace Rts.Core
{
    // 命令の種類。移動・攻撃・採集・建設・生産は、これを実装して OrderKinds に登録して足す。
    public interface IOrderKind
    {
        string Id { get; }

        // 命令を受けた刻みに 1 度だけ呼ぶ。false なら列に入れず OrderRefused を出す (作業員でないユニットに採集させたときなど)。
        bool Accepts(Game game, Unit unit, Order order);

        // 列の先頭にある間、刻みごとに 1 度呼ぶ。Done か Failed を返すと列から外し、次の命令に移る。
        OrderStatus Advance(Game game, Unit unit, Order order);
    }
}

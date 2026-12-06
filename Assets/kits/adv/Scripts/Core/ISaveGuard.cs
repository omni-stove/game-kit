namespace Adv.Core
{
    // 段階の途中の状態が保存に載せられないとき、段階の実行側がこれを実装して保存を断らせる。
    public interface ISaveGuard
    {
        bool CanSave { get; }
    }
}

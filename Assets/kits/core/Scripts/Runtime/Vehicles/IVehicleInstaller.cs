namespace GameKit.Runtime
{
    // ジャンルの部品 (撃ち合いの耐久・座席の武器など) を、乗り物が初めて使われたときに足す口。
    // シーンに置いた乗り物ごとに部品を足して回らずに済むよう、ジャンルの kit が VehicleInstallers に登録する。
    public interface IVehicleInstaller
    {
        // 小さいほど先に足す。
        int Order { get; }

        void Install(Vehicle vehicle);
    }
}

using UnityEngine;

namespace GameKit.Runtime
{
    // 走る乗り物がぶつかったときにダメージを受けるもの。体力の持ち方と倒した者の扱いはジャンルが決めるので、VehicleImpactDamage はこの口だけを見る。
    // ぶつかった Collider の親をたどって探すので、体力を持つ部品にこの口を実装する。
    public interface IVehicleImpactTarget
    {
        // ログに出す識別子。
        string ImpactId { get; }

        // 倒れているなど、もうダメージを受けないときは false。
        bool CanTakeImpact { get; }

        // 残りの体力。ログに出す。
        int ImpactHealth { get; }

        Transform ImpactRoot { get; }

        // ダメージを与える。driver は運転している人の体 (いなければ null)、vehicleId は倒したときに何で倒したかとして残す Id。
        void TakeImpact(int amount, Vector3 from, Transform driver, string vehicleId);
    }
}

using System;
using GameKit.Core;

namespace GameKit.Runtime
{
    // 乗り物の耐久の受け手。弾や爆発の当たり方はジャンルごとに違うので、Vehicle は体力の増減と部位の倍率だけをこの口で受け渡しする。
    // 乗り物の GameObject にこの口を持つ部品が無ければ、Vehicle は自分で体力だけを持つ (VehicleHealthHull)。
    public interface IVehicleHull
    {
        int Health { get; }

        int MaxHealth { get; }

        bool IsDestroyed { get; }

        // 引数は減った量。
        event Action<int> Damaged;

        // 体力が 0 になったとき。
        event Action Depleted;

        // 体力を満たし直したとき。
        event Action Restored;

        // Vehicle が初めて使われたときに 1 度呼ぶ。id と maxHealth は乗り物の定義か Inspector の値。
        void Bind(Vehicle vehicle, string id, int maxHealth);

        void Unbind(Vehicle vehicle);

        // 乗り物の値を当て直したとき。体力の最大を変えて満たし直す。
        void Configure(VehicleSpec spec);

        // 燃えている間に減る分。燃やした者の扱いは受け手が決める。
        void TakeBurnDamage(int amount);

        void ClearParts();

        // 部位に当たったダメージに倍率を掛け、当たったら Vehicle.ReportPartDamage で知らせる。
        void BindPart(VehiclePart part, float damageMultiplier);

        // 体力が尽きて、乗っている人を降ろす前に呼ぶ。爆発させるかなど、壊れ方はジャンルが決める。
        void OnDestroyed();
    }
}

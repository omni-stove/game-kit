namespace GameKit.Core
{
    // 壊れたときの爆発の既定の値。爆発が人や物にどう当たるかはジャンルが決めるので、ここでは乗り物の定義が持つ数の既定だけを置く。
    public static class VehicleWreckBlast
    {
        public const int DefaultMaxDamage = 150;

        public const float DefaultRadius = 8f;

        public const float DefaultFullDamageRadius = 2f;

        public const int DefaultStructureDamage = 150;
    }
}

using System.Numerics;

namespace RailShooter.Core
{
    // 出現表から出た 1 機の敵。当たりと体力は Target が持つ。
    public sealed class Enemy
    {
        internal Enemy(EnemyKind kind, SpawnSpec spawn, Target target, float distance)
        {
            Kind = kind;
            Spawn = spawn;
            Target = target;
            Distance = distance;
            Offset = spawn.Offset;
            CrossDirection = spawn.Offset.X > 0f ? -1f : 1f;
            GunTimer = kind.Gun?.Interval ?? 0f;
        }

        public EnemyKind Kind { get; }

        public SpawnSpec Spawn { get; }

        public Target Target { get; }

        public Vector3 Position => Target.Position;

        // 道筋の上の道のり。Formation はこれが進み、Cross と Turret は出た道のりのまま。
        public float Distance { get; internal set; }

        // 道筋の向きに対する横と縦のずれ。Cross はこの横が動く。
        public Vector2 Offset { get; internal set; }

        public float Seconds { get; internal set; }

        // Cross が横へ進む向き。出た側の反対へ進み、真ん中から出たら右へ進む。
        internal float CrossDirection { get; }

        // 次に撃つまでの秒数。
        internal float GunTimer { get; set; }
    }
}

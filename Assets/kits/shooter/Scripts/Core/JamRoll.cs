using System;
using GameKit.Core;

namespace Shooter.Core
{
    // Func<float> でなく interface にするのは、テストが固定の値の列を返す実装を名前の付いた型として渡せるようにするため。
    public interface IJamRoll
    {
        float Draw();
    }

    public sealed class JamRoll : IJamRoll
    {
        private readonly BehaviorRandom _random;

        public JamRoll(int seed)
        {
            _random = new BehaviorRandom(seed);
        }

        public float Draw()
        {
            return _random.NextFloat();
        }

        public static JamRoll ForWeapon(string weaponId)
        {
            return new JamRoll(SeedFor(weaponId));
        }

        // string.GetHashCode は .NET で起動ごとに変わるので使わず、FNV-1a (32 ビット) で Id から種を決める。
        public static int SeedFor(string weaponId)
        {
            if (string.IsNullOrEmpty(weaponId))
            {
                throw new ArgumentException("weaponId must not be empty", nameof(weaponId));
            }

            unchecked
            {
                var hash = 2166136261u;
                foreach (var c in weaponId)
                {
                    hash ^= c;
                    hash *= 16777619u;
                }

                return (int)hash;
            }
        }
    }
}

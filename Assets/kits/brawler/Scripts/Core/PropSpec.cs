using GameKit.Core;

namespace Brawler.Core
{
    // 引数名を JSON の項目名と同じにするのは、SpecJsonReader が断った引数名からどの項目の誤りかを示すため。
    public sealed class PropSpec
    {
        public const int DefaultHealth = 1;

        public PropSpec(float x, float z, int health = DefaultHealth, string drop = null)
        {
            X = SpawnSpec.Finite(x, nameof(x));
            Z = SpawnSpec.Finite(z, nameof(z));
            Health = SpecGuard.AtLeast(health, 1, nameof(health));
            Drop = SpecGuard.ReferenceId(drop);
        }

        public float X { get; }

        public float Z { get; }

        public int Health { get; }

        public string Drop { get; }

        public bool Drops => Drop.Length > 0;
    }
}

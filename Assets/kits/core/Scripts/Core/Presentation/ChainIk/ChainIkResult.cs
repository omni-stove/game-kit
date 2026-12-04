using System.Collections.Generic;
using System.Numerics;

namespace GameKit.Core
{
    // 骨の局所の軸はリグごとに違うので、TwoBoneIkResult と同じく世界の向きへ左から掛ける差分で返す。
    // Rotations[i] は付け根から i 番目の骨に、それより親の骨を回したあとで掛ける。
    // 既定値の struct では並びが null になるので、struct にしない。
    public sealed class ChainIkResult
    {
        public ChainIkResult(IReadOnlyList<Quaternion> rotations, IReadOnlyList<Vector3> positions, bool reached)
        {
            Rotations = rotations;
            Positions = positions;
            Reached = reached;
        }

        public IReadOnlyList<Quaternion> Rotations { get; }

        public IReadOnlyList<Vector3> Positions { get; }

        public bool Reached { get; }
    }
}

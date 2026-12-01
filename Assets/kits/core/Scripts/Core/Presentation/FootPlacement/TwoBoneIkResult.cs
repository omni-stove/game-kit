using System.Numerics;

namespace GameKit.Core
{
    // 骨の局所の軸はリグごとに違うので、局所の回転でなく世界の向きへ左から掛ける差分で返す。MidRotation は付け根を回したあとの中間に掛ける。
    public readonly struct TwoBoneIkResult
    {
        public TwoBoneIkResult(Quaternion rootRotation, Quaternion midRotation, Vector3 midPosition, Vector3 tipPosition, bool reached)
        {
            RootRotation = rootRotation;
            MidRotation = midRotation;
            MidPosition = midPosition;
            TipPosition = tipPosition;
            Reached = reached;
        }

        public Quaternion RootRotation { get; }

        public Quaternion MidRotation { get; }

        public Vector3 MidPosition { get; }

        public Vector3 TipPosition { get; }

        public bool Reached { get; }
    }
}

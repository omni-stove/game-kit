using System.Numerics;

namespace Arena.Core
{
    // 入力の機器から切り離すのは、テストと相手の機体の思考で同じ進行を機器無しで進めるため。
    public readonly struct InputFrame
    {
        public static InputFrame None => default;

        // 長さ 1 を超える分を切り詰めるのは、斜めに倒したときだけ速く動かないようにするため。
        public InputFrame(Vector2 move, bool jump, bool dash, bool fireGun, bool fireBomb, bool firePod)
        {
            var length = move.Length();
            Move = float.IsNaN(length) || float.IsInfinity(length) ? Vector2.Zero : length > 1f ? move / length : move;
            Jump = jump;
            Dash = dash;
            FireGun = fireGun;
            FireBomb = fireBomb;
            FirePod = firePod;
        }

        // 画面の上 (+Y) をカメラの奥とする。カメラは機体の後ろから回るので、世界の向きへは進行がカメラの向きで回し直す。
        public Vector2 Move { get; }

        public bool Jump { get; }

        public bool Dash { get; }

        public bool FireGun { get; }

        public bool FireBomb { get; }

        public bool FirePod { get; }

        public bool Fires(PartSlot slot)
        {
            switch (slot)
            {
                case PartSlot.Gun:
                    return FireGun;
                case PartSlot.Bomb:
                    return FireBomb;
                case PartSlot.Pod:
                    return FirePod;
                default:
                    return false;
            }
        }
    }
}

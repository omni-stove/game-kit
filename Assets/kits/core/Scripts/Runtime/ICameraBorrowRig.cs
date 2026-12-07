using UnityEngine;
using UnityEngine.InputSystem;

namespace GameKit.Runtime
{
    // 死亡カメラ・観戦・フォトモード (DeathCamView) が持ち主のカメラを借りる間、持ち主の視点の部品 (三人称の引き・覗き込み・視点の入力など) を止め、
    // 壁で止める動かし方を借りるための口。持ち主の部品はゲームごとに違うので、DeathCamView.ConfigureRig でゲームが渡す。
    public interface ICameraBorrowRig
    {
        // 借りるカメラ。無ければ null。
        Camera Camera { get; }

        float MaxPitch { get; }

        // 味方の肩越しに置くときの、目から見た位置 (右・上・前、m)。
        Vector3 ShoulderOffset { get; }

        // フォトモードが動ける範囲の中心にする、持ち主の目の位置。
        Vector3 EyePosition { get; }

        // 借りる直前に呼ぶ。持ち主の部品がカメラを置き直さないよう止め、元の状態を覚える。
        void Suspend(bool keepFirstPerson);

        // 返すときに呼ぶ。reenableView が false なら、止めた部品は止めたままにする (倒れたままのときなど)。
        void Resume(bool reenableView);

        // origin から offset の先へ置くとき、途中の壁の手前で止めた位置。ignoreRoot の配下には当たらない。
        Vector3 ResolveBoomPosition(Vector3 origin, Vector3 offset, Transform ignoreRoot);

        // from から delta だけ動かすとき、壁に沿って滑らせて壁の中へ入らない位置。
        Vector3 ResolveFreeMove(Vector3 from, Vector3 delta);

        // action が null なら、持ち主の視点の入力を読む。
        Vector2 ReadLookDegrees(InputAction action, float deltaSeconds);
    }
}

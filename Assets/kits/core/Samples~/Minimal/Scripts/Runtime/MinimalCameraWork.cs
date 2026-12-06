using System;
using GameKit.Runtime;
using UnityEngine;
using NumericsVector3 = System.Numerics.Vector3;

namespace GameKit.Samples.Minimal
{
    // 当てたときの手応えとプレイヤーの追い方を MinimalBootstrap から分けるのは、Awake と Update が走らない Edit Mode のテストで、
    // TargetHit から CameraRig と ScreenEffects に届くことを確かめられるようにするため。
    public sealed class MinimalCameraWork : IDisposable
    {
        // CameraRig はパンチを向きの足し分 (度) として当てるので、x を負にして見上げる向きに跳ねさせる。
        public static readonly Vector3 HitPunchDirection = new Vector3(-1f, 0f, 0f);

        private readonly MinimalCameraMotion _motion;
        private readonly NumericsVector3 _focusLift;
        private MinimalGame _game;

        public MinimalCameraWork(CameraRig rig, ScreenEffects effects, MinimalSpec spec)
        {
            Rig = rig != null ? rig : throw new ArgumentNullException(nameof(rig));
            Effects = effects != null ? effects : throw new ArgumentNullException(nameof(effects));
            Spec = spec ?? throw new ArgumentNullException(nameof(spec));
            _motion = new MinimalCameraMotion(spec.CameraOffset);

            // 体の真ん中を追い、カメラは足元からオフセットの所に置く。シーンを組んだときのカメラと同じ見え方にするため。
            _focusLift = new NumericsVector3(0f, spec.PlayerHeight * 0.5f, 0f);
            Rig.Offset = MinimalStage.ToUnity(spec.CameraOffset - _focusLift);
        }

        public CameraRig Rig { get; }

        public ScreenEffects Effects { get; }

        public MinimalSpec Spec { get; }

        public MinimalCameraMotion Motion => _motion;

        public MinimalGame Game => _game;

        public bool IsHeld => Rig.IsSuspended;

        // やり直すたびにゲームを作り直すので、新しいゲームを渡し直して、前のゲームの知らせを外す。
        public void Watch(MinimalGame game)
        {
            if (game == null)
            {
                throw new ArgumentNullException(nameof(game));
            }

            Unwatch();
            _game = game;
            _game.TargetHit += OnTargetHit;
            _game.PlayerFell += OnPlayerFell;
            _motion.Reset(game.PlayerPosition, game.Facing);
            Rig.Follow(Focus, () => _motion.Input);
            Rig.Snap();
        }

        public void Step(float deltaSeconds)
        {
            if (_game != null)
            {
                _motion.Step(_game.PlayerPosition, _game.Facing, deltaSeconds);
            }
        }

        // カットの間は CutscenePlayer がカメラを動かすので、CameraRig に書かせない。戻るときはカットの後の位置から遅れて寄らず、プレイヤーに置き直す。
        public void Hold(bool held)
        {
            if (Rig.IsSuspended == held)
            {
                return;
            }

            Rig.Suspend(held);
            if (!held)
            {
                Snap();
            }
        }

        // 移動先へ飛んだときのように、遅れて追うと床の上を長く滑って見えるときに呼ぶ。
        public void Snap()
        {
            if (_game == null)
            {
                return;
            }

            _motion.Reset(_game.PlayerPosition, _game.Facing);
            Rig.Snap();
        }

        public void Dispose()
        {
            Unwatch();

            // 消えた後も CameraRig が外したゲームの位置を読みに来ないよう、追う先を外す。Rig が先に消えていれば外す先も無い。
            if (Rig != null)
            {
                Rig.Unfollow();
            }
        }

        private void Unwatch()
        {
            if (_game == null)
            {
                return;
            }

            _game.TargetHit -= OnTargetHit;
            _game.PlayerFell -= OnPlayerFell;
            _game = null;
        }

        private NumericsVector3 Focus()
        {
            return _game.PlayerPosition + _focusLift;
        }

        private void OnTargetHit(MinimalTarget target)
        {
            Rig.Punch(HitPunchDirection, Spec.HitCameraPunch);
            Effects.Pulse(Spec.HitScreenPulseId);
        }

        private void OnPlayerFell()
        {
            Snap();
        }
    }
}

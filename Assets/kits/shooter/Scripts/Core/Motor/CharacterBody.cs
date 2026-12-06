using System;
using System.Numerics;
using GameKit.World;

namespace Shooter.Core
{
    // 他のプレイヤーは世界に入れない。予測するクライアントには他人の確定位置が無く、当てるとサーバーと毎回食い違うため。
    public sealed class CharacterBody
    {
        private const float _probeInset = 0.05f;

        private readonly CapsuleMover _mover;

        public CharacterBody(IWorldCollision world, CapsuleMoverSpec moverSpec, StanceGeometry geometry)
        {
            World = world ?? throw new ArgumentNullException(nameof(world));
            MoverSpec = moverSpec ?? throw new ArgumentNullException(nameof(moverSpec));
            Geometry = geometry ?? throw new ArgumentNullException(nameof(geometry));
            var standing = geometry.Standing;
            _mover = new CapsuleMover(world, moverSpec, geometry.Radius, standing.Height, new Vector3(0f, standing.CenterY, 0f));
        }

        public IWorldCollision World { get; }

        public CapsuleMoverSpec MoverSpec { get; }

        public StanceGeometry Geometry { get; }

        public int LayerMask => MoverSpec.LayerMask;

        public float Radius => Geometry.Radius;

        public Vector3 Position => _mover.Position;

        public bool IsGrounded => _mover.IsGrounded;

        public PlayerStance Stance { get; private set; }

        public bool IsCrouched => Stance == PlayerStance.Crouching;

        public StanceShape Current => Geometry.Shape(Stance);

        public float FeetY(Vector3 position)
        {
            return position.Y + Current.BottomY;
        }

        public Vector3 EyePosition(Vector3 position)
        {
            return new Vector3(position.X, position.Y + Current.EyeY, position.Z);
        }

        public void ApplyStance(bool crouched)
        {
            ApplyStance(crouched ? PlayerStance.Crouching : PlayerStance.Standing);
        }

        public void ApplyStance(PlayerStance stance)
        {
            var shape = Geometry.Shape(stance);
            _mover.SetShape(shape.Height, new Vector3(0f, shape.CenterY, 0f));
            Stance = stance;
        }

        public void Place(Vector3 position, bool grounded)
        {
            _mover.Place(position, grounded ? CapsuleContacts.Below : CapsuleContacts.None);
        }

        public CapsuleContacts Move(Vector3 displacement)
        {
            return _mover.Move(displacement);
        }

        // PlayerController.SnapToGround と同じ手順。足元を調べる球を体の半径より細くするのは、skin の隙間で触れている面に始めから重なって当たりを外さないため。
        public bool SnapToGround(bool startedGrounded, float verticalVelocity)
        {
            var reach = MoverSpec.StepOffset;
            if (!GroundSnap.ShouldProbe(startedGrounded, IsGrounded, verticalVelocity, reach))
            {
                return false;
            }

            var radius = Geometry.Radius;
            var probe = Math.Max(radius - _probeInset, radius * 0.5f);
            var shape = Current;
            var half = Math.Max((shape.Height * 0.5f) - radius, 0f);
            var center = Position + new Vector3(0f, shape.CenterY, 0f);
            var lift = radius - probe;
            var top = center + new Vector3(0f, half, 0f);
            var bottom = center - new Vector3(0f, half, 0f);
            if (!World.CapsuleCast(top, bottom, probe, -Vector3.UnitY, lift + MoverSpec.SkinWidth + reach, LayerMask, out var hit)
                || hit.Distance <= 0f
                || !GroundSnap.IsFooting(
                    Math.Max(0f, hit.Distance - lift),
                    reach + MoverSpec.SkinWidth,
                    FootingNormalY(hit, bottom.Y),
                    MoverSpec.SlopeLimitDegrees)
                || !World.Raycast(
                    bottom,
                    -Vector3.UnitY,
                    GroundSnap.MaxFloorBelowLength(radius, reach, MoverSpec.SlopeLimitDegrees) + MoverSpec.SkinWidth,
                    LayerMask,
                    out var below)
                || below.Distance > GroundSnap.FloorBelowLength(radius, reach, below.Normal.Y, MoverSpec.SlopeLimitDegrees) + MoverSpec.SkinWidth)
            {
                return false;
            }

            _mover.Move(new Vector3(0f, -hit.Distance, 0f));
            return true;
        }

        // 段の角に当たると法線は角を丸めた斜めの向きになり坂と見分けられない。CapsuleMover と同じく、当たった点から面の奥へ寄せた所を真下へ調べ、その面の法線を使う。
        private float FootingNormalY(WorldHit hit, float originY)
        {
            var normal = hit.Normal;
            var slopeFloor = (float)Math.Cos(MoverSpec.SlopeLimitDegrees * (Math.PI / 180.0));
            if (normal.Y >= slopeFloor || normal.Y <= 0f)
            {
                return normal.Y;
            }

            var flatLength = (float)Math.Sqrt((normal.X * normal.X) + (normal.Z * normal.Z));
            if (flatLength <= 1e-4f)
            {
                return normal.Y;
            }

            var inset = Math.Min(MoverSpec.SkinWidth, Radius * 0.5f);
            var origin = new Vector3(
                hit.Point.X - (normal.X / flatLength * inset),
                originY,
                hit.Point.Z - (normal.Z / flatLength * inset));
            var length = originY - hit.Point.Y + MoverSpec.SkinWidth;
            return World.Raycast(origin, -Vector3.UnitY, length, LayerMask, out var face) ? face.Normal.Y : normal.Y;
        }

        public bool HasHeadroomToStand()
        {
            return IsStandingClear(Position);
        }

        public bool HasHeadroomFor(PlayerStance stance)
        {
            var shape = Geometry.Shape(stance);
            return _mover.IsClear(Position, shape.Height, new Vector3(0f, shape.CenterY, 0f));
        }

        public bool IsStandingClear(Vector3 position)
        {
            var standing = Geometry.Standing;
            return _mover.IsClear(position, standing.Height, new Vector3(0f, standing.CenterY, 0f));
        }
    }
}

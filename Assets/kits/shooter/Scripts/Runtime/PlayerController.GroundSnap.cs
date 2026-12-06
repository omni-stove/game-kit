using Shooter.Core;
using UnityEngine;

namespace Shooter.Runtime
{
    // 接地中の下向きの速さ (PlayerMotor.GroundedVerticalSpeed) を大きくして下りに付いて行かせないのは、平地でも段の縁を出るたびに
    // その速さで落ち始め、崖から出たときの落ち方まで変わるため。離れた tick にだけ、stepOffset までの下の床へ体を下ろす。
    public sealed partial class PlayerController
    {
        private const int MaxGroundSnapHits = 8;

        // 足元を調べる球を体の半径より細くする。FindPlatformUnderFeet と同じく、skin の隙間で触れている面に始めから重なって当たりを外さないため
        private const float _groundSnapProbeInset = 0.05f;

        private static readonly RaycastHit[] _groundSnapBuffer = new RaycastHit[MaxGroundSnapHits];

        private Vector3 _snapVelocity;
        private Vector3 _snapPosition;
        private bool _snapMoved;

        public bool SnappedToGround { get; private set; }

        // CharacterController.velocity は最後の Move 1 回分から出るので、吸い付けた tick は真下向きになり、腕振りや体のアニメが止まる。
        // 移動と吸い付けを 1 回の Move にまとめないのは、床から離れたかが移動の Move の後でないと分からないため。
        // 吸い付けた後に体が別の Move (遮蔽への移動など) で動いたら、そちらの速さを返す。
        public Vector3 Velocity
        {
            get
            {
                if (_controller == null)
                {
                    return Vector3.zero;
                }

                return _snapMoved && transform.position == _snapPosition ? _snapVelocity : _controller.velocity;
            }
        }

        private CollisionFlags SnapToGround(bool startedGrounded, Vector3 before, CollisionFlags collisions, float deltaSeconds)
        {
            SnappedToGround = false;
            _snapMoved = false;
            var reach = _controller.stepOffset;
            if (!GroundSnap.ShouldProbe(startedGrounded, _controller.isGrounded, _motor.Velocity.Y, reach))
            {
                return collisions;
            }

            var radius = _controller.radius;
            var probe = Mathf.Max(radius - _groundSnapProbeInset, radius * 0.5f);
            var center = transform.TransformPoint(_controller.center);
            var half = Mathf.Max((_controller.height * 0.5f) - radius, 0f);
            var origin = center + (Vector3.down * half);
            var lift = radius - probe;
            var count = Physics.SphereCastNonAlloc(
                origin,
                probe,
                Vector3.down,
                _groundSnapBuffer,
                lift + _controller.skinWidth + reach,
                _headroomMask,
                QueryTriggerInteraction.Ignore);

            if (!TryFindSnapFooting(count, lift, reach, origin.y, out var drop) || !HasFloorBelow(origin, radius, reach))
            {
                return collisions;
            }

            var walkedVelocity = _controller.velocity;
            var landed = _controller.Move(Vector3.down * drop);
            SnappedToGround = _controller.isGrounded;
            _snapMoved = true;
            _snapPosition = transform.position;
            _snapVelocity = deltaSeconds > 0f ? (_snapPosition - before) / deltaSeconds : walkedVelocity;
            return collisions | landed;
        }

        private CollisionFlags ClearGroundSnap(CollisionFlags collisions)
        {
            SnappedToGround = false;
            _snapMoved = false;
            return collisions;
        }

        // 段の角に当たると法線は角を丸めた斜めの向きになり坂と見分けられない。CapsuleMover と同じく、当たった点から面の奥へ寄せた所を真下へ調べ、その面の法線を使う。
        private float FootingNormalY(RaycastHit hit, float originY)
        {
            var normal = hit.normal;
            var slopeFloor = Mathf.Cos(_controller.slopeLimit * Mathf.Deg2Rad);
            if (normal.y >= slopeFloor || normal.y <= 0f)
            {
                return normal.y;
            }

            var flat = new Vector3(normal.x, 0f, normal.z);
            if (flat.magnitude <= 1e-4f)
            {
                return normal.y;
            }

            var inset = Mathf.Min(_controller.skinWidth, _controller.radius * 0.5f);
            var from = hit.point - (flat.normalized * inset);
            from.y = originY;
            var length = originY - hit.point.y + _controller.skinWidth;
            return Physics.Raycast(from, Vector3.down, out var face, length, _headroomMask, QueryTriggerInteraction.Ignore)
                ? face.normal.y
                : normal.y;
        }

        private bool HasFloorBelow(Vector3 origin, float radius, float reach)
        {
            var length = GroundSnap.MaxFloorBelowLength(radius, reach, _controller.slopeLimit) + _controller.skinWidth;
            var count = Physics.RaycastNonAlloc(origin, Vector3.down, _groundSnapBuffer, length, _headroomMask, QueryTriggerInteraction.Ignore);
            var body = transform;
            for (var i = 0; i < count; i++)
            {
                var hit = _groundSnapBuffer[i];
                if (hit.collider != null && !hit.collider.transform.IsChildOf(body)
                    && hit.distance <= GroundSnap.FloorBelowLength(radius, reach, hit.normal.y, _controller.slopeLimit) + _controller.skinWidth)
                {
                    return true;
                }
            }

            return false;
        }

        private bool TryFindSnapFooting(int count, float lift, float reach, float originY, out float drop)
        {
            drop = 0f;
            var found = false;
            var nearest = float.PositiveInfinity;
            var body = transform;
            for (var i = 0; i < count; i++)
            {
                var hit = _groundSnapBuffer[i];

                // 始めから重なっている当たりは距離 0・点なしで返り、足元の床の高さを持たない。
                if (hit.collider == null || hit.distance <= 0f || hit.collider.transform.IsChildOf(body))
                {
                    continue;
                }

                if (hit.distance >= nearest)
                {
                    continue;
                }

                nearest = hit.distance;
                found = GroundSnap.IsFooting(
                    Mathf.Max(0f, hit.distance - lift), reach + _controller.skinWidth, FootingNormalY(hit, originY), _controller.slopeLimit);
            }

            if (!found)
            {
                return false;
            }

            // 球の当たりの距離まで下ろせば、細くした分 (lift) だけ体の底が床より下に行くが、Move は床で止まるのでめり込まない。
            drop = nearest;
            return true;
        }
    }
}

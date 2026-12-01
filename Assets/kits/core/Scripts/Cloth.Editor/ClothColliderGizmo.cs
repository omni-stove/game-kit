using Unity.Mathematics;
using UnityEditor;
using UnityEngine;

namespace GameKit.Cloth.Editor
{
    public static class ClothColliderGizmo
    {
        public const int CapsuleSideLines = 4;

        private static readonly Color _selectedColor = new Color(1f, 0.6f, 0.1f, 1f);
        private static readonly Color _idleColor = new Color(1f, 0.6f, 0.1f, 0.35f);

        [DrawGizmo(GizmoType.Selected | GizmoType.NonSelected | GizmoType.Pickable)]
        private static void Draw(ClothCollider collider, GizmoType type)
        {
            Gizmos.color = (type & GizmoType.Selected) != 0 ? _selectedColor : _idleColor;
            var shape = collider.GetWorldShape();
            Gizmos.DrawWireSphere(shape.Start, shape.Radius);
            if (shape.Kind != ClothColliderKind.Capsule)
            {
                return;
            }

            Gizmos.DrawWireSphere(shape.End, shape.Radius);
            var lines = CapsuleSideLinePoints(shape);
            for (var i = 0; i < lines.Length; i += 2)
            {
                Gizmos.DrawLine(lines[i], lines[i + 1]);
            }
        }

        public static Vector3[] CapsuleSideLinePoints(ClothColliderShape shape)
        {
            var axis = shape.End - shape.Start;
            var length = math.length(axis);
            if (length <= 0f)
            {
                return new Vector3[0];
            }

            var direction = axis / length;
            // 軸が上向きに近いと上との外積が潰れるので、そのときは横を基準にする。
            var side = math.normalize(math.cross(direction, math.abs(direction.y) < 0.99f ? new float3(0f, 1f, 0f) : new float3(1f, 0f, 0f)));
            var up = math.cross(direction, side);
            var points = new Vector3[CapsuleSideLines * 2];
            for (var i = 0; i < CapsuleSideLines; i++)
            {
                var angle = 2f * math.PI * i / CapsuleSideLines;
                var offset = (side * math.cos(angle) + up * math.sin(angle)) * shape.Radius;
                points[i * 2] = shape.Start + offset;
                points[i * 2 + 1] = shape.End + offset;
            }

            return points;
        }
    }
}

using System;
using System.Numerics;
using GameKit.World;

namespace Action3D.Core
{
    // 箱をステージの箱と動く足場に当てながら動かす。縦・左右 (X)・前後 (Z) の順に 1 軸ずつ動かし、当たった軸だけを止める。
    // 縦を先に動かすのは、着地してから水平に滑らせ、床の継ぎ目に横から引っかからないようにするため。
    public static class StageCollision
    {
        // 浮動小数の誤差でわずかにめり込んだ面も、接しているものとして扱う深さ。
        // 動く足場に運ばれた体は足場の上面と ulp ほどずれるので、これが無いとめり込んだ足場を素通りして落ちる。
        public const float Skin = 1e-3f;

        public static Aabb3 Move(Stage stage, Aabb3 box, Vector3 delta, MovingPlatform ignore, out BoxContacts contacts, out MovingPlatform ground)
        {
            if (stage == null)
            {
                throw new ArgumentNullException(nameof(stage));
            }

            if (!WorldGeometry.IsFinite(delta))
            {
                throw new ArgumentOutOfRangeException(nameof(delta), delta, "delta must be finite");
            }

            contacts = BoxContacts.None;
            ground = null;

            var dy = Sweep(stage, box, 1, delta.Y, ignore, out var hitY);
            box = box.Moved(new Vector3(0f, dy, 0f));
            if (hitY != null)
            {
                if (delta.Y < 0f)
                {
                    contacts |= BoxContacts.Below;
                    ground = hitY as MovingPlatform;
                }
                else
                {
                    contacts |= BoxContacts.Above;
                }
            }

            var dx = Sweep(stage, box, 0, delta.X, ignore, out var hitX);
            box = box.Moved(new Vector3(dx, 0f, 0f));
            if (hitX != null)
            {
                contacts |= delta.X < 0f ? BoxContacts.Left : BoxContacts.Right;
            }

            var dz = Sweep(stage, box, 2, delta.Z, ignore, out var hitZ);
            box = box.Moved(new Vector3(0f, 0f, dz));
            if (hitZ != null)
            {
                contacts |= delta.Z < 0f ? BoxContacts.Back : BoxContacts.Front;
            }

            return box;
        }

        // axis (0 が X、1 が Y、2 が Z) の向きへ distance だけ動かそうとしたら、何かに当たって止まるか。
        public static bool Blocked(Stage stage, Aabb3 box, int axis, float distance, MovingPlatform ignore)
        {
            if (stage == null)
            {
                throw new ArgumentNullException(nameof(stage));
            }

            if (axis < 0 || axis > 2)
            {
                throw new ArgumentOutOfRangeException(nameof(axis), axis, "axis must be 0, 1 or 2");
            }

            Sweep(stage, box, axis, distance, ignore, out var hit);
            return hit != null;
        }

        // 当たったものは、ステージの箱なら Stage、動く足場ならその MovingPlatform で返す。何にも当たらなければ null。
        private static float Sweep(Stage stage, Aabb3 box, int axis, float distance, MovingPlatform ignore, out object hit)
        {
            hit = null;
            if (distance == 0f)
            {
                return 0f;
            }

            // めり込みを押し戻すと道のりの符号が変わることがあるので、向きは動かす前の符号で固定する。
            var direction = distance > 0f ? 1f : -1f;
            var allowed = distance;
            var clipped = false;
            foreach (var block in stage.Blocks)
            {
                clipped |= Clip(box, block, axis, direction, ref allowed);
            }

            foreach (var platform in stage.Platforms)
            {
                if (!ReferenceEquals(platform, ignore))
                {
                    clipped |= Clip(box, platform.Box, axis, direction, ref allowed);
                }
            }

            if (!clipped)
            {
                return distance;
            }

            hit = stage;

            // 同じ距離で床の箱と足場の両方に当たったときは、運んでもらえるよう足場を取る。
            foreach (var platform in stage.Platforms)
            {
                if (!ReferenceEquals(platform, ignore) && Reaches(box, platform.Box, axis, direction)
                    && Math.Abs(Gap(box, platform.Box, axis, direction) - allowed) <= 1e-6f)
                {
                    hit = platform;
                    break;
                }
            }

            return allowed;
        }

        private static bool Clip(Aabb3 box, Aabb3 solid, int axis, float direction, ref float allowed)
        {
            if (!Reaches(box, solid, axis, direction))
            {
                return false;
            }

            var gap = Gap(box, solid, axis, direction);
            if (gap * direction < allowed * direction)
            {
                allowed = gap;
                return true;
            }

            return false;
        }

        // 動く向きの先にあって、ほかの 2 軸で重なる箱か。Skin より深くめり込んでいる箱は、押し出す向きが分からないので当たらないものとする。
        private static bool Reaches(Aabb3 box, Aabb3 solid, int axis, float direction)
        {
            for (var other = 0; other < 3; other++)
            {
                if (other == axis)
                {
                    continue;
                }

                if (!(WorldGeometry.Axis(box.Min, other) < WorldGeometry.Axis(solid.Max, other) - Skin
                    && WorldGeometry.Axis(solid.Min, other) + Skin < WorldGeometry.Axis(box.Max, other)))
                {
                    return false;
                }
            }

            return Gap(box, solid, axis, direction) * direction >= -Skin;
        }

        // 動く向きに、箱が solid に触れるまでの道のり (向き付き)。少しめり込んでいれば、押し戻す向きの小さな値になる。
        private static float Gap(Aabb3 box, Aabb3 solid, int axis, float direction)
        {
            return direction > 0f
                ? WorldGeometry.Axis(solid.Min, axis) - WorldGeometry.Axis(box.Max, axis)
                : WorldGeometry.Axis(solid.Max, axis) - WorldGeometry.Axis(box.Min, axis);
        }
    }
}

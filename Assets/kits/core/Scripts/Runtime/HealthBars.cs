using System;
using GameKit.Core;
using UnityEngine;

namespace GameKit.Runtime
{
    // 体の上に浮かべる体力バー。体の子に Bar を置き、その子 (Body) に差し替えのプレハブか、無ければ仮の箱を入れる。
    // 残りは Bar の横の倍率で見せるので、差し替えのプレハブも満タンの長さで作り、中心を原点にする。
    public static class HealthBars
    {
        public const string BarName = "Bar";
        public const string BodyName = "Body";

        public static readonly Color StandInColor = new Color(0.3f, 0.95f, 0.4f);

        // top は体の足元から頭までの高さ。Bar はその上に spec.Gap を空けて置く。
        // spec.Facing が None でなければ Bar に FaceCamera を付け、カメラの方へ向ける。
        public static Transform Create(Transform actor, float top, HealthBarSpec spec, GameObject prefab, Color color, Material material)
        {
            if (actor == null)
            {
                throw new ArgumentNullException(nameof(actor));
            }

            if (spec == null)
            {
                throw new ArgumentNullException(nameof(spec));
            }

            var bar = new GameObject(BarName).transform;
            bar.SetParent(actor, false);
            bar.localPosition = new Vector3(0f, Height(top, spec), 0f);
            if (prefab != null)
            {
                UnityEngine.Object.Instantiate(prefab, bar, false).name = BodyName;
            }
            else
            {
                StandInShapes.Box(BodyName, bar, new Vector3(spec.Width, spec.Height, spec.Depth), color, material);
            }

            if (spec.Facing != CameraFacing.None)
            {
                bar.gameObject.AddComponent<FaceCamera>().Facing = spec.Facing;
            }

            return bar;
        }

        public static Transform Create(Transform actor, float top, HealthBarSpec spec, GameObject prefab, Material material)
        {
            return Create(actor, top, spec, prefab, StandInColor, material);
        }

        // 足元から Bar の真ん中までの高さ。体と別に動かすキットが、毎フレーム置き直すときに使う。
        public static float Height(float top, HealthBarSpec spec)
        {
            if (spec == null)
            {
                throw new ArgumentNullException(nameof(spec));
            }

            return top + spec.Gap;
        }

        public static void Show(Transform bar, float fraction)
        {
            if (bar == null)
            {
                throw new ArgumentNullException(nameof(bar));
            }

            bar.localScale = new Vector3(HealthBarSpec.Fraction(fraction), 1f, 1f);
        }

        public static void Show(Transform bar, int current, int max)
        {
            Show(bar, HealthBarSpec.Fraction(current, max));
        }
    }
}

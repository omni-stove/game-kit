using UnityEngine;

namespace GameKit.Runtime
{
    // 差し替えの絵が空のときだけ使う仮の形。白で作り、色は描くときに GUI.color で付ける。
    public static class TouchShapes
    {
        public const int DefaultSize = 128;

        // thickness は半径に対する縁の太さの割合。1 以上なら塗りつぶした円になる。
        public static Texture2D Circle(int size, float thickness)
        {
            size = Mathf.Max(size, 8);
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = "TouchShape",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
                hideFlags = HideFlags.DontSave,
            };

            var pixels = new Color32[size * size];
            var radius = size * 0.5f;
            var inner = radius * (1f - Mathf.Clamp01(thickness));
            for (var y = 0; y < size; y++)
            {
                for (var x = 0; x < size; x++)
                {
                    var distance = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(radius, radius));

                    // 縁を 1px ぼかし、拡大しても段が目立たないようにする。
                    var outer = Mathf.Clamp01(radius - distance);
                    var hole = inner <= 0f ? 1f : Mathf.Clamp01(distance - inner);
                    var alpha = (byte)Mathf.RoundToInt(255f * outer * hole);
                    pixels[(y * size) + x] = new Color32(255, 255, 255, alpha);
                }
            }

            texture.SetPixels32(pixels);
            texture.Apply(false);
            return texture;
        }
    }
}

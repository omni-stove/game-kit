using System;
using UnityEditor;
using UnityEngine;

namespace GameKit.Cloth.Editor
{
    public sealed class ClothBakeResult : IDisposable
    {
        public ClothBakeResult(ClothBakedClip clip, Texture2D positions)
        {
            Clip = clip != null ? clip : throw new ArgumentNullException(nameof(clip));
            Positions = positions != null ? positions : throw new ArgumentNullException(nameof(positions));
        }

        public ClothBakedClip Clip { get; private set; }

        public Texture2D Positions { get; private set; }

        // 保存した後のアセットまで消さないよう、保存していないものだけを捨てる。
        public void Dispose()
        {
            DestroyUnsaved(Clip);
            DestroyUnsaved(Positions);
            Clip = null;
            Positions = null;
        }

        private static void DestroyUnsaved(UnityEngine.Object created)
        {
            if (created != null && !EditorUtility.IsPersistent(created))
            {
                UnityEngine.Object.DestroyImmediate(created);
            }
        }
    }
}

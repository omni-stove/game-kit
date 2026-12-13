using UnityEngine;

namespace GameKit.Cloth
{
    public interface IClothBakedFrameSource
    {
        ClothBakedClip Clip { get; }

        ClothBakedFrame Write(double clipTime, bool loop, RenderTexture target);
    }
}

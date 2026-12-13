using UnityEngine;

namespace GameKit.Cloth
{
    public interface IClothTexelLayout
    {
        ClothTexelLayoutKind Kind { get; }

        ClothTexelPlacement Place(Mesh mesh);
    }
}

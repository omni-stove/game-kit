using UnityEngine;

namespace GameKit.Cloth
{
    public enum ClothGpuQueue
    {
        Async,
        Normal,
    }

    // 流し先の判断を SystemInfo を持たない環境でも確かめられるよう、端末の能力を差し替えられる形で受け取る。
    public interface IClothGpuCapabilities
    {
        bool SupportsAsyncCompute { get; }

        bool SupportsGraphicsFence { get; }
    }

    public sealed class ClothSystemGpuCapabilities : IClothGpuCapabilities
    {
        public static readonly ClothSystemGpuCapabilities Instance = new ClothSystemGpuCapabilities();

        private ClothSystemGpuCapabilities()
        {
        }

        public bool SupportsAsyncCompute => SystemInfo.supportsAsyncCompute;

        public bool SupportsGraphicsFence => SystemInfo.supportsGraphicsFence;
    }
}

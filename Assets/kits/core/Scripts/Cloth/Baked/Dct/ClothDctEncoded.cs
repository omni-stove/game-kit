using System;
using System.Collections.Generic;

namespace GameKit.Cloth
{
    public sealed class ClothDctEncoded
    {
        private readonly float[] _steps;
        private readonly byte[] _data;
        private readonly int[] _frameOffsets;
        private readonly float[] _maxChannelErrors;

        internal ClothDctEncoded(
            ClothDctGrid grid, float[] steps, byte[] data, int[] frameOffsets, long coefficientCount, long zeroCount, float[] maxChannelErrors)
        {
            Grid = grid;
            _steps = steps;
            _data = data;
            _frameOffsets = frameOffsets;
            CoefficientCount = coefficientCount;
            ZeroCount = zeroCount;
            _maxChannelErrors = maxChannelErrors;
        }

        public ClothDctGrid Grid { get; }

        public int FrameCount => _frameOffsets.Length - 1;

        public IReadOnlyList<float> Steps => _steps;

        public IReadOnlyList<byte> Data => _data;

        public IReadOnlyList<int> FrameOffsets => _frameOffsets;

        public int ByteCount => _data.Length;

        public long CoefficientCount { get; }

        public long ZeroCount { get; }

        public double ZeroRatio => CoefficientCount > 0 ? ZeroCount / (double)CoefficientCount : 0d;

        // 正規化した各軸の値で、テクスチャの中のテクセルだけを比べたずれの最大。
        public IReadOnlyList<float> MaxChannelErrors => _maxChannelErrors;

        public ClothDctDecoder CreateDecoder()
        {
            return new ClothDctDecoder(Grid, _steps, _data, _frameOffsets);
        }

        internal byte[] CopyData()
        {
            return (byte[])_data.Clone();
        }

        internal int[] CopyFrameOffsets()
        {
            return (int[])_frameOffsets.Clone();
        }

        internal float[] CopySteps()
        {
            return (float[])_steps.Clone();
        }

        public override string ToString()
        {
            return $"{Grid}, {FrameCount} frames, {ByteCount} bytes, {ZeroRatio:P1} zero";
        }
    }
}

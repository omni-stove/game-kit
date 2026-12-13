using System;
using System.Collections.Generic;
using UnityEngine;

namespace GameKit.Cloth.Tests
{
    // 正規化した位置テクスチャの全フレームと、それを元の座標へ戻すバウンディングの組。
    public sealed class ClothDctTestFrames
    {
        public const float Amplitude = 0.1f;
        public const float CrossAmplitude = 0.05f;

        private ClothDctTestFrames(int width, int height, float[][] frames, Vector3 boundsMin, Vector3 boundsMax)
        {
            Width = width;
            Height = height;
            Frames = frames;
            BoundsMin = boundsMin;
            BoundsMax = boundsMax;
        }

        public int Width { get; }

        public int Height { get; }

        public float[][] Frames { get; }

        public Vector3 BoundsMin { get; }

        public Vector3 BoundsMax { get; }

        public Vector3 Size => BoundsMax - BoundsMin;

        // 1 m 四方の布を size × size の格子にし、X 方向と Z 方向の正弦波を 1 周期で frameCount フレームかけて流す。
        public static ClothDctTestFrames SineCloth(int size, int frameCount)
        {
            var boundsMin = new Vector3(0f, -(Amplitude + CrossAmplitude), 0f);
            var boundsMax = new Vector3(1f, Amplitude + CrossAmplitude, 1f);
            var frames = new float[frameCount][];
            for (var f = 0; f < frameCount; f++)
            {
                var phase = 2d * Math.PI * f / frameCount;
                var frame = new float[size * size * 3];
                for (var j = 0; j < size; j++)
                {
                    for (var i = 0; i < size; i++)
                    {
                        var x = size > 1 ? i / (double)(size - 1) : 0d;
                        var z = size > 1 ? j / (double)(size - 1) : 0d;
                        var y = Amplitude * Math.Sin(2d * Math.PI * i / 64d - phase)
                            + CrossAmplitude * Math.Sin(2d * Math.PI * j / 64d - phase);
                        var index = (j * size + i) * 3;
                        frame[index] = (float)((x - boundsMin.x) / (boundsMax.x - boundsMin.x));
                        frame[index + 1] = (float)((y - boundsMin.y) / (boundsMax.y - boundsMin.y));
                        frame[index + 2] = (float)((z - boundsMin.z) / (boundsMax.z - boundsMin.z));
                    }
                }

                frames[f] = frame;
            }

            return new ClothDctTestFrames(size, size, frames, boundsMin, boundsMax);
        }

        public static ClothDctTestFrames Random(int width, int height, int frameCount, int seed)
        {
            var random = new System.Random(seed);
            var frames = new float[frameCount][];
            for (var f = 0; f < frameCount; f++)
            {
                frames[f] = new float[width * height * 3];
                for (var i = 0; i < frames[f].Length; i++)
                {
                    frames[f][i] = (float)random.NextDouble();
                }
            }

            return new ClothDctTestFrames(width, height, frames, Vector3.zero, Vector3.one);
        }

        public float[] Tolerances(float toleranceMillimeters)
        {
            return ClothDctCodec.ChannelTolerances(toleranceMillimeters, Size.x, Size.y, Size.z);
        }

        public ClothDctEncoded Encode(float toleranceMillimeters)
        {
            return ClothDctCodec.Encode(Width, Height, Frames, Tolerances(toleranceMillimeters));
        }

        // テクセルごとに元の座標でのずれの長さを測り、そのフレームでの最大を m で返す。
        public double FrameErrorMeters(ClothDctDecoder decoder, int frame)
        {
            decoder.Seek(frame);
            var max = 0d;
            for (var y = 0; y < Height; y++)
            {
                for (var x = 0; x < Width; x++)
                {
                    var sum = 0d;
                    for (var c = 0; c < 3; c++)
                    {
                        var diff = ((double)decoder.ValueAt(x, y, c) - Frames[frame][(y * Width + x) * 3 + c]) * Size[c];
                        sum += diff * diff;
                    }

                    max = Math.Max(max, Math.Sqrt(sum));
                }
            }

            return max;
        }

        public IReadOnlyList<double> FrameErrorsMeters(ClothDctDecoder decoder)
        {
            var errors = new double[Frames.Length];
            for (var f = 0; f < Frames.Length; f++)
            {
                errors[f] = FrameErrorMeters(decoder, f);
            }

            return errors;
        }
    }
}

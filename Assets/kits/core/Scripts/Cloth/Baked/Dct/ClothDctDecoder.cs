using System;
using System.Collections.Generic;
using System.IO;

namespace GameKit.Cloth
{
    public sealed class ClothDctDecoder
    {
        private readonly float[] _steps;
        private readonly byte[] _data;
        private readonly int[] _frameOffsets;
        private readonly float[] _state;
        private readonly float[] _coefficients;
        private readonly float[] _inverse = new float[ClothDctCodec.BlockArea];
        private readonly byte[] _shifts;

        // バイト列は写さずに持つ。clip の圧縮データをもう 1 つ抱えると、圧縮した意味が薄れるため。
        public ClothDctDecoder(ClothDctGrid grid, IReadOnlyList<float> steps, byte[] data, int[] frameOffsets)
        {
            if (grid.Width < 1 || grid.Height < 1)
            {
                throw new ArgumentException("the grid is empty", nameof(grid));
            }

            _steps = ClothDctCodec.CheckSteps(steps, nameof(steps));
            _data = data ?? throw new ArgumentNullException(nameof(data));
            if (frameOffsets == null)
            {
                throw new ArgumentNullException(nameof(frameOffsets));
            }

            var error = CheckOffsets(frameOffsets, data.Length);
            if (error != null)
            {
                throw new InvalidDataException(error);
            }

            _frameOffsets = (int[])frameOffsets.Clone();
            Grid = grid;
            _state = new float[grid.StateLength];
            _coefficients = new float[grid.CoefficientCount];
            _shifts = new byte[grid.UnitCount];
        }

        public ClothDctGrid Grid { get; }

        public int FrameCount => _frameOffsets.Length - 1;

        // まだどのフレームも展開していないときは -1。
        public int Current { get; private set; } = -1;

        public IReadOnlyList<float> State => _state;

        public static string CheckOffsets(int[] frameOffsets, int byteCount)
        {
            if (frameOffsets == null || frameOffsets.Length < 2)
            {
                return $"has {frameOffsets?.Length ?? 0} frame offsets, fewer than 2";
            }

            if (frameOffsets[0] != 0)
            {
                return $"starts its first frame at byte {frameOffsets[0]}, not 0";
            }

            for (var f = 1; f < frameOffsets.Length; f++)
            {
                if (frameOffsets[f] < frameOffsets[f - 1])
                {
                    return $"starts frame {f} at byte {frameOffsets[f]}, before frame {f - 1} at {frameOffsets[f - 1]}";
                }
            }

            var last = frameOffsets[frameOffsets.Length - 1];
            return last != byteCount ? $"ends its frames at byte {last}, but holds {byteCount} bytes" : null;
        }

        public void Reset()
        {
            Array.Clear(_state, 0, _state.Length);
            Current = -1;
        }

        // 前へ進むときは間のフレームの差だけを足し、戻るときは 1 フレーム目から作り直す。差を引いて戻すと丸めの誤差が符号化側とずれるため。
        public void Seek(int frame)
        {
            CheckFrame(frame, nameof(frame));
            if (frame < Current)
            {
                Reset();
            }

            while (Current < frame)
            {
                ReadFrame(Current + 1, _coefficients);
                ClothDctCodec.ApplyFrame(Grid, _coefficients, _state, _inverse);
                Current++;
            }
        }

        public void ReadFrame(int frame, float[] coefficients)
        {
            CheckFrame(frame, nameof(frame));
            ClothDctCodec.DecodeFrame(Grid, _steps, _data, _frameOffsets[frame], _frameOffsets[frame + 1], coefficients, _shifts);
        }

        // 逆 DCT は線形なので、何フレーム分の差でも係数を足してから 1 回逆変換すれば同じ所へ着く。GPU へ渡す回数を 1 回で済ませるため。
        public void Accumulate(int first, int last, float[] coefficients)
        {
            CheckFrame(first, nameof(first));
            CheckFrame(last, nameof(last));
            if (last < first)
            {
                throw new ArgumentException($"frame {last} comes before frame {first}", nameof(last));
            }

            if (first == last)
            {
                ReadFrame(first, coefficients);
                return;
            }

            if (coefficients == null || coefficients.Length != Grid.CoefficientCount)
            {
                throw new ArgumentException($"must hold {Grid.CoefficientCount} coefficients", nameof(coefficients));
            }

            Array.Clear(coefficients, 0, coefficients.Length);
            for (var f = first; f <= last; f++)
            {
                ReadFrame(f, _coefficients);
                for (var i = 0; i < coefficients.Length; i++)
                {
                    coefficients[i] += _coefficients[i];
                }
            }
        }

        // 今の位置を動かさずに、指定したフレームを復元した値を state に書く。補間の行き先を作るため。
        public void Peek(int frame, float[] state)
        {
            CheckFrame(frame, nameof(frame));
            if (state == null || state.Length != Grid.StateLength)
            {
                throw new ArgumentException($"must hold {Grid.StateLength} values", nameof(state));
            }

            int first;
            if (Current >= 0 && frame >= Current)
            {
                Array.Copy(_state, state, _state.Length);
                first = Current + 1;
            }
            else
            {
                Array.Clear(state, 0, state.Length);
                first = 0;
            }

            for (var f = first; f <= frame; f++)
            {
                ReadFrame(f, _coefficients);
                ClothDctCodec.ApplyFrame(Grid, _coefficients, state, _inverse);
            }
        }

        public float ValueAt(int x, int y, int channel)
        {
            if (x < 0 || x >= Grid.Width || y < 0 || y >= Grid.Height)
            {
                throw new ArgumentOutOfRangeException(nameof(x), $"{x},{y} is outside {Grid.Width}x{Grid.Height}");
            }

            if (channel < 0 || channel >= ClothDctCodec.ChannelCount)
            {
                throw new ArgumentOutOfRangeException(nameof(channel), channel, $"must be 0 to {ClothDctCodec.ChannelCount - 1}");
            }

            return _state[Grid.StateIndex(x, y, channel)];
        }

        public void CopyTexels(float[] texels)
        {
            if (texels == null || texels.Length != Grid.TexelLength)
            {
                throw new ArgumentException($"must hold {Grid.TexelLength} values", nameof(texels));
            }

            for (var y = 0; y < Grid.Height; y++)
            {
                for (var x = 0; x < Grid.Width; x++)
                {
                    for (var c = 0; c < ClothDctCodec.ChannelCount; c++)
                    {
                        texels[Grid.TexelIndex(x, y, c)] = _state[Grid.StateIndex(x, y, c)];
                    }
                }
            }
        }

        private void CheckFrame(int frame, string name)
        {
            if (frame < 0 || frame >= FrameCount)
            {
                throw new ArgumentOutOfRangeException(name, frame, $"must be 0 to {FrameCount - 1}");
            }
        }
    }
}

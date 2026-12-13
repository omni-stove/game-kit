using System;
using System.Collections.Generic;
using System.IO;

namespace GameKit.Cloth
{
    // UnityEngine の型を使わないのは、Compute Shader の無い環境の展開と、エディタの外のツールでの検証を同じ式で行うため。
    public static class ClothDctCodec
    {
        public const int BlockSize = 8;
        public const int BlockArea = BlockSize * BlockSize;
        public const int ChannelCount = 3;
        public const int MaxRefineShift = 8;
        public const float MinStep = 1e-5f;
        public const float MaxStep = 1f;

        private const int MaxQuantized = 1 << 30;

        private static readonly float[] BasisTable = BuildBasis();
        private static readonly int[] ZigzagTable = BuildZigzag();
        private static readonly float[] ShiftScales = BuildShiftScales();

        public static IReadOnlyList<float> Basis => BasisTable;

        public static IReadOnlyList<int> Zigzag => ZigzagTable;

        public static void Forward(float[] block, int blockOffset, float[] coefficients, int coefficientOffset)
        {
            CheckSpan(block, blockOffset, nameof(block));
            CheckSpan(coefficients, coefficientOffset, nameof(coefficients));
            for (var v = 0; v < BlockSize; v++)
            {
                for (var u = 0; u < BlockSize; u++)
                {
                    var sum = 0d;
                    for (var y = 0; y < BlockSize; y++)
                    {
                        var bv = (double)BasisTable[v * BlockSize + y];
                        for (var x = 0; x < BlockSize; x++)
                        {
                            sum += bv * BasisTable[u * BlockSize + x] * block[blockOffset + y * BlockSize + x];
                        }
                    }

                    coefficients[coefficientOffset + v * BlockSize + u] = (float)sum;
                }
            }
        }

        // ClothDctDecode.compute と同じ並びで float のまま足す。符号化側もこれで復元値を作るので、CPU の展開は符号化側と一致する。
        public static void Inverse(float[] coefficients, int coefficientOffset, float[] block, int blockOffset)
        {
            CheckSpan(coefficients, coefficientOffset, nameof(coefficients));
            CheckSpan(block, blockOffset, nameof(block));
            for (var y = 0; y < BlockSize; y++)
            {
                for (var x = 0; x < BlockSize; x++)
                {
                    var sum = 0f;
                    for (var v = 0; v < BlockSize; v++)
                    {
                        var bv = BasisTable[v * BlockSize + y];
                        for (var u = 0; u < BlockSize; u++)
                        {
                            sum += bv * BasisTable[u * BlockSize + x] * coefficients[coefficientOffset + v * BlockSize + u];
                        }
                    }

                    block[blockOffset + y * BlockSize + x] = sum;
                }
            }
        }

        // 許容誤差は頂点の位置のずれの長さとして受け取り、各軸へ 1/√3 ずつ割り振って、3 軸がそろってずれても長さが許容誤差に収まるようにする。
        public static float[] ChannelTolerances(float toleranceMillimeters, float sizeX, float sizeY, float sizeZ)
        {
            if (!(toleranceMillimeters >= 0f) || float.IsInfinity(toleranceMillimeters))
            {
                throw new ArgumentOutOfRangeException(nameof(toleranceMillimeters), toleranceMillimeters, "must be finite and not negative");
            }

            var axis = toleranceMillimeters * 0.001d / Math.Sqrt(ChannelCount);
            return new[]
            {
                NormalizedTolerance(axis, sizeX, nameof(sizeX)),
                NormalizedTolerance(axis, sizeY, nameof(sizeY)),
                NormalizedTolerance(axis, sizeZ, nameof(sizeZ)),
            };
        }

        public static float Dequantize(int quantized, float step, int shift)
        {
            return quantized * (step * ShiftScales[shift]);
        }

        public static ClothDctEncoded Encode(int width, int height, IReadOnlyList<float[]> frames, IReadOnlyList<float> tolerances)
        {
            var grid = new ClothDctGrid(width, height);
            CheckFrames(grid, frames);
            var steps = CheckSteps(tolerances, nameof(tolerances));

            var state = new float[grid.StateLength];
            var target = new float[BlockArea];
            var residual = new float[BlockArea];
            var coefficients = new float[BlockArea];
            var quantized = new int[BlockArea];
            var dequantized = new float[BlockArea];
            var inverse = new float[BlockArea];
            var chosenQuantized = new int[BlockArea];
            var chosenInverse = new float[BlockArea];
            var frameQuantized = new int[grid.CoefficientCount];
            var shifts = new byte[grid.UnitCount];
            var writer = new MemoryStream();
            var offsets = new int[frames.Count + 1];
            var maxErrors = new float[ChannelCount];
            long zeros = 0;

            for (var f = 0; f < frames.Count; f++)
            {
                offsets[f] = checked((int)writer.Length);
                var frame = frames[f];
                for (var by = 0; by < grid.BlocksY; by++)
                {
                    for (var bx = 0; bx < grid.BlocksX; bx++)
                    {
                        for (var c = 0; c < ChannelCount; c++)
                        {
                            GatherResidual(grid, frame, state, bx, by, c, target, residual);
                            Forward(residual, 0, coefficients, 0);

                            var chosenShift = -1;
                            var chosenAny = false;
                            var chosenError = 0f;
                            for (var shift = 0; shift <= MaxRefineShift; shift++)
                            {
                                if (!TryQuantize(coefficients, steps[c], shift, quantized, dequantized, out var any))
                                {
                                    if (chosenShift < 0)
                                    {
                                        throw new ArgumentException(
                                            $"frame {f} has values too large to quantize with the step {steps[c]} on channel {c}", nameof(frames));
                                    }

                                    break;
                                }

                                if (any)
                                {
                                    Inverse(dequantized, 0, inverse, 0);
                                }
                                else
                                {
                                    Array.Clear(inverse, 0, BlockArea);
                                }

                                var error = UnitError(grid, state, bx, by, c, target, inverse);
                                chosenShift = shift;
                                chosenAny = any;
                                chosenError = error;
                                Array.Copy(quantized, chosenQuantized, BlockArea);
                                Array.Copy(inverse, chosenInverse, BlockArea);
                                if (error <= steps[c])
                                {
                                    break;
                                }
                            }

                            var unit = grid.UnitOf(bx, by, c);
                            Array.Copy(chosenQuantized, 0, frameQuantized, unit * BlockArea, BlockArea);
                            shifts[unit] = (byte)chosenShift;
                            maxErrors[c] = Math.Max(maxErrors[c], chosenError);
                            if (chosenAny)
                            {
                                AddBlock(grid, state, bx, by, c, chosenInverse);
                            }
                        }
                    }
                }

                zeros += WriteFrame(writer, grid, frameQuantized, shifts);
            }

            offsets[frames.Count] = checked((int)writer.Length);
            return new ClothDctEncoded(grid, steps, writer.ToArray(), offsets, (long)grid.CoefficientCount * frames.Count, zeros, maxErrors);
        }

        public static void DecodeFrame(ClothDctGrid grid, IReadOnlyList<float> steps, byte[] data, int start, int end, float[] coefficients)
        {
            DecodeFrame(grid, steps, data, start, end, coefficients, new byte[grid.UnitCount]);
        }

        // shifts は呼ぶ側が持つ作業用の配列で、毎フレームの展開で確保し直さないために受け取る。
        public static void DecodeFrame(
            ClothDctGrid grid, IReadOnlyList<float> steps, byte[] data, int start, int end, float[] coefficients, byte[] shifts)
        {
            if (data == null)
            {
                throw new ArgumentNullException(nameof(data));
            }

            if (start < 0 || end < start || end > data.Length)
            {
                throw new ArgumentOutOfRangeException(nameof(start), start, $"the frame {start}..{end} is outside the {data.Length} bytes");
            }

            if (coefficients == null || coefficients.Length != grid.CoefficientCount)
            {
                throw new ArgumentException($"must hold {grid.CoefficientCount} coefficients", nameof(coefficients));
            }

            if (shifts == null || shifts.Length != grid.UnitCount)
            {
                throw new ArgumentException($"must hold {grid.UnitCount} shifts", nameof(shifts));
            }

            if (steps == null || steps.Count != ChannelCount)
            {
                throw new ArgumentException($"must hold {ChannelCount} steps", nameof(steps));
            }

            Array.Clear(coefficients, 0, coefficients.Length);
            Array.Clear(shifts, 0, shifts.Length);
            var position = start;

            var shiftCount = ReadVarUInt(data, ref position, end);
            if (shiftCount > (uint)grid.UnitCount)
            {
                throw new InvalidDataException($"a frame lists {shiftCount} refined blocks, more than {grid.UnitCount}");
            }

            var unit = -1L;
            for (var i = 0u; i < shiftCount; i++)
            {
                unit += ReadVarUInt(data, ref position, end) + 1L;
                if (unit >= grid.UnitCount)
                {
                    throw new InvalidDataException($"a frame refines block {unit}, outside {grid.UnitCount}");
                }

                if (position >= end)
                {
                    throw new InvalidDataException("a frame ends inside its refined blocks");
                }

                var shift = data[position++];
                if (shift < 1 || shift > MaxRefineShift)
                {
                    throw new InvalidDataException($"a frame refines block {unit} by {shift}, outside 1..{MaxRefineShift}");
                }

                shifts[unit] = shift;
            }

            var count = grid.CoefficientCount;
            var index = 0L;
            while (true)
            {
                var run = ReadVarUInt(data, ref position, end);
                if (run > count - index)
                {
                    throw new InvalidDataException($"a frame skips past its {count} coefficients");
                }

                index += run;
                if (index == count)
                {
                    break;
                }

                var value = ToSigned(ReadVarUInt(data, ref position, end));
                if (value == 0)
                {
                    throw new InvalidDataException("a frame stores a zero after a run of zeros");
                }

                var at = (int)index;
                var u = at / BlockArea;
                coefficients[u * BlockArea + ZigzagTable[at % BlockArea]] = Dequantize(value, steps[u % ChannelCount], shifts[u]);
                index++;
                if (index == count)
                {
                    break;
                }
            }

            if (position != end)
            {
                throw new InvalidDataException($"a frame has {end - position} bytes left over");
            }
        }

        // 係数が 0 だけのブロックは足しても値が変わらないので逆変換を飛ばす。符号化側も同じ所を飛ばすので結果は一致する。
        public static void ApplyFrame(ClothDctGrid grid, float[] coefficients, float[] state, float[] inverse)
        {
            if (coefficients == null || coefficients.Length != grid.CoefficientCount)
            {
                throw new ArgumentException($"must hold {grid.CoefficientCount} coefficients", nameof(coefficients));
            }

            if (state == null || state.Length != grid.StateLength)
            {
                throw new ArgumentException($"must hold {grid.StateLength} values", nameof(state));
            }

            if (inverse == null || inverse.Length < BlockArea)
            {
                throw new ArgumentException($"must hold {BlockArea} values", nameof(inverse));
            }

            for (var by = 0; by < grid.BlocksY; by++)
            {
                for (var bx = 0; bx < grid.BlocksX; bx++)
                {
                    for (var c = 0; c < ChannelCount; c++)
                    {
                        var offset = grid.UnitOf(bx, by, c) * BlockArea;
                        if (IsZero(coefficients, offset))
                        {
                            continue;
                        }

                        Inverse(coefficients, offset, inverse, 0);
                        AddBlock(grid, state, bx, by, c, inverse);
                    }
                }
            }
        }

        private static void GatherResidual(ClothDctGrid grid, float[] frame, float[] state, int bx, int by, int c, float[] target, float[] residual)
        {
            // テクスチャの外にはみ出す所は端の値を伸ばして埋め、ブロックの中に段差を作らないようにする。
            for (var y = 0; y < BlockSize; y++)
            {
                var py = by * BlockSize + y;
                var sy = Math.Min(py, grid.Height - 1);
                for (var x = 0; x < BlockSize; x++)
                {
                    var px = bx * BlockSize + x;
                    var sx = Math.Min(px, grid.Width - 1);
                    var i = y * BlockSize + x;
                    target[i] = frame[grid.TexelIndex(sx, sy, c)];
                    residual[i] = target[i] - state[grid.StateIndex(px, py, c)];
                }
            }
        }

        private static float UnitError(ClothDctGrid grid, float[] state, int bx, int by, int c, float[] target, float[] inverse)
        {
            var error = 0f;
            for (var y = 0; y < BlockSize; y++)
            {
                var py = by * BlockSize + y;
                if (py >= grid.Height)
                {
                    break;
                }

                for (var x = 0; x < BlockSize; x++)
                {
                    var px = bx * BlockSize + x;
                    if (px >= grid.Width)
                    {
                        break;
                    }

                    var i = y * BlockSize + x;
                    var restored = state[grid.StateIndex(px, py, c)] + inverse[i];
                    error = Math.Max(error, Math.Abs(target[i] - restored));
                }
            }

            return error;
        }

        private static void AddBlock(ClothDctGrid grid, float[] state, int bx, int by, int c, float[] inverse)
        {
            for (var y = 0; y < BlockSize; y++)
            {
                for (var x = 0; x < BlockSize; x++)
                {
                    var index = grid.StateIndex(bx * BlockSize + x, by * BlockSize + y, c);
                    state[index] = state[index] + inverse[y * BlockSize + x];
                }
            }
        }

        private static bool TryQuantize(float[] coefficients, float step, int shift, int[] quantized, float[] dequantized, out bool any)
        {
            any = false;
            var shifted = (double)(step * ShiftScales[shift]);
            for (var i = 0; i < BlockArea; i++)
            {
                var rounded = Math.Round(coefficients[i] / shifted, MidpointRounding.AwayFromZero);
                if (!(Math.Abs(rounded) <= MaxQuantized))
                {
                    return false;
                }

                var q = (int)rounded;
                quantized[i] = q;
                dequantized[i] = Dequantize(q, step, shift);
                any |= q != 0;
            }

            return true;
        }

        private static long WriteFrame(MemoryStream writer, ClothDctGrid grid, int[] frameQuantized, byte[] shifts)
        {
            var refined = 0u;
            foreach (var shift in shifts)
            {
                if (shift != 0)
                {
                    refined++;
                }
            }

            WriteVarUInt(writer, refined);
            var previous = -1;
            for (var unit = 0; unit < shifts.Length; unit++)
            {
                if (shifts[unit] == 0)
                {
                    continue;
                }

                WriteVarUInt(writer, (uint)(unit - previous - 1));
                writer.WriteByte(shifts[unit]);
                previous = unit;
            }

            long zeros = 0;
            var run = 0u;
            var count = grid.CoefficientCount;
            for (var index = 0; index < count; index++)
            {
                var unit = index / BlockArea;
                var q = frameQuantized[unit * BlockArea + ZigzagTable[index % BlockArea]];
                if (q == 0)
                {
                    zeros++;
                    run++;
                    continue;
                }

                WriteVarUInt(writer, run);
                WriteVarUInt(writer, ToUnsigned(q));
                run = 0;
            }

            if (run > 0)
            {
                WriteVarUInt(writer, run);
            }

            return zeros;
        }

        private static void WriteVarUInt(MemoryStream writer, uint value)
        {
            while (value >= 0x80u)
            {
                writer.WriteByte((byte)(value | 0x80u));
                value >>= 7;
            }

            writer.WriteByte((byte)value);
        }

        private static uint ReadVarUInt(byte[] data, ref int position, int end)
        {
            var value = 0u;
            for (var shift = 0; shift < 35; shift += 7)
            {
                if (position >= end)
                {
                    throw new InvalidDataException("a frame ends inside a number");
                }

                var b = data[position++];
                if (shift == 28 && b > 0x0F)
                {
                    throw new InvalidDataException("a frame holds a number larger than 32 bits");
                }

                value |= (uint)(b & 0x7F) << shift;
                if ((b & 0x80) == 0)
                {
                    return value;
                }
            }

            throw new InvalidDataException("a frame holds a number longer than 5 bytes");
        }

        // 符号を最下位ビットへ移し、絶対値の小さい負の値も短いバイト列に収める。
        private static uint ToUnsigned(int value)
        {
            return (uint)((value << 1) ^ (value >> 31));
        }

        private static int ToSigned(uint value)
        {
            return (int)(value >> 1) ^ -(int)(value & 1u);
        }

        private static bool IsZero(float[] coefficients, int offset)
        {
            for (var i = 0; i < BlockArea; i++)
            {
                if (coefficients[offset + i] != 0f)
                {
                    return false;
                }
            }

            return true;
        }

        private static float NormalizedTolerance(double axisMeters, float size, string name)
        {
            if (float.IsNaN(size) || float.IsInfinity(size) || size < 0f)
            {
                throw new ArgumentOutOfRangeException(name, size, "must be finite and not negative");
            }

            // 幅 0 の軸は正規化するとどの位置も 0 になり、刻みを細かくしても得るものが無いので最も粗い刻みにする。
            if (size == 0f)
            {
                return MaxStep;
            }

            var tolerance = axisMeters / size;
            return (float)Math.Max(MinStep, Math.Min(MaxStep, tolerance));
        }

        internal static float[] CheckSteps(IReadOnlyList<float> steps, string name)
        {
            if (steps == null)
            {
                throw new ArgumentNullException(name);
            }

            if (steps.Count != ChannelCount)
            {
                throw new ArgumentException($"must hold {ChannelCount} values, but holds {steps.Count}", name);
            }

            var result = new float[ChannelCount];
            for (var c = 0; c < ChannelCount; c++)
            {
                var step = steps[c];
                if (!(step >= MinStep && step <= MaxStep))
                {
                    throw new ArgumentOutOfRangeException(name, step, $"channel {c} must be {MinStep} to {MaxStep}");
                }

                result[c] = step;
            }

            return result;
        }

        private static void CheckFrames(ClothDctGrid grid, IReadOnlyList<float[]> frames)
        {
            if (frames == null)
            {
                throw new ArgumentNullException(nameof(frames));
            }

            if (frames.Count < 1)
            {
                throw new ArgumentException("must hold at least 1 frame", nameof(frames));
            }

            for (var f = 0; f < frames.Count; f++)
            {
                var frame = frames[f];
                if (frame == null)
                {
                    throw new ArgumentException($"frame {f} is null", nameof(frames));
                }

                if (frame.Length != grid.TexelLength)
                {
                    throw new ArgumentException($"frame {f} holds {frame.Length} values, not {grid.TexelLength} for {grid}", nameof(frames));
                }

                for (var i = 0; i < frame.Length; i++)
                {
                    if (float.IsNaN(frame[i]) || float.IsInfinity(frame[i]))
                    {
                        throw new ArgumentException($"frame {f} holds {frame[i]} at {i}", nameof(frames));
                    }
                }
            }
        }

        private static void CheckSpan(float[] array, int offset, string name)
        {
            if (array == null)
            {
                throw new ArgumentNullException(name);
            }

            if (offset < 0 || offset > array.Length - BlockArea)
            {
                throw new ArgumentOutOfRangeException(name, offset, $"needs {BlockArea} values from the offset");
            }
        }

        private static float[] BuildBasis()
        {
            var basis = new float[BlockArea];
            for (var u = 0; u < BlockSize; u++)
            {
                var scale = u == 0 ? Math.Sqrt(1d / BlockSize) : Math.Sqrt(2d / BlockSize);
                for (var x = 0; x < BlockSize; x++)
                {
                    basis[u * BlockSize + x] = (float)(scale * Math.Cos((2 * x + 1) * u * Math.PI / (2 * BlockSize)));
                }
            }

            return basis;
        }

        // 低い周波数から並べると、高い周波数の 0 が後ろにまとまって 1 つの長いランに詰まる。
        private static int[] BuildZigzag()
        {
            var order = new int[BlockArea];
            var i = 0;
            for (var sum = 0; sum <= 2 * (BlockSize - 1); sum++)
            {
                var low = Math.Max(0, sum - (BlockSize - 1));
                var high = Math.Min(sum, BlockSize - 1);
                if (sum % 2 == 0)
                {
                    for (var row = high; row >= low; row--)
                    {
                        order[i++] = row * BlockSize + (sum - row);
                    }
                }
                else
                {
                    for (var row = low; row <= high; row++)
                    {
                        order[i++] = row * BlockSize + (sum - row);
                    }
                }
            }

            return order;
        }

        private static float[] BuildShiftScales()
        {
            var scales = new float[MaxRefineShift + 1];
            for (var k = 0; k <= MaxRefineShift; k++)
            {
                scales[k] = 1f / (1 << k);
            }

            return scales;
        }
    }
}

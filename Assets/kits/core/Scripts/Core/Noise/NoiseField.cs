using System;
using System.Numerics;

namespace GameKit.Core
{
    public sealed class NoiseField
    {
        private readonly Node _root;

        public NoiseField(NoiseSpec spec)
        {
            Spec = spec ?? throw new ArgumentNullException(nameof(spec));
            _root = Build(spec.Root, spec.Seed);
        }

        public NoiseSpec Spec { get; }

        public float Sample(float x, float y)
        {
            return _root.Sample(x, y);
        }

        public float Sample(float x, float y, float z)
        {
            return _root.Sample(x, y, z);
        }

        public static FastNoiseLite CreateNoise(NoiseBasisSpec basis, int seed)
        {
            if (basis == null)
            {
                throw new ArgumentNullException(nameof(basis));
            }

            return new FastNoiseLite
            {
                Seed = unchecked(seed + basis.SeedOffset),
                NoiseType = basis.NoiseType,
                Frequency = basis.Frequency,
                RotationType3D = basis.Rotation3D,
                CellularDistanceFunction = basis.DistanceFunction,
                CellularReturnType = basis.ReturnType,
                CellularJitter = basis.Jitter,
            };
        }

        public static FastNoiseLite CreateNoise(NoiseFractalSpec fractal, int seed)
        {
            if (fractal == null)
            {
                throw new ArgumentNullException(nameof(fractal));
            }

            var noise = CreateNoise(fractal.Source, seed);
            noise.FractalType = fractal.FractalType;
            noise.Octaves = fractal.Octaves;
            noise.Lacunarity = fractal.Lacunarity;
            noise.Gain = fractal.Gain;
            noise.WeightedStrength = fractal.WeightedStrength;
            noise.PingPongStrength = fractal.PingPongStrength;
            return noise;
        }

        public static FastNoiseLite CreateWarp(NoiseWarpSpec warp, int seed)
        {
            if (warp == null)
            {
                throw new ArgumentNullException(nameof(warp));
            }

            // FastNoiseLite は重ねないワープにもオクターブから求めた縮みを掛けるので、重ねないときは 1 オクターブにして振れ幅を書いた値のままにする。
            var layered = warp.Fractal != NoiseWarpFractalType.None;
            return new FastNoiseLite
            {
                Seed = unchecked(seed + warp.SeedOffset),
                Frequency = warp.Frequency,
                RotationType3D = warp.Rotation3D,
                DomainWarpType = warp.WarpType,
                DomainWarpAmplitude = warp.Amplitude,
                DomainWarpFractalType = warp.Fractal,
                Octaves = layered ? warp.Octaves : 1,
                Lacunarity = warp.Lacunarity,
                Gain = warp.Gain,
            };
        }

        private static Node Build(NoiseNodeSpec spec, int seed)
        {
            switch (spec)
            {
                case NoiseBasisSpec basis:
                    return new NoiseNode(CreateNoise(basis, seed));
                case NoiseFractalSpec fractal:
                    return new NoiseNode(CreateNoise(fractal, seed));
                case NoiseWarpSpec warp:
                    return new WarpNode(CreateWarp(warp, seed), Build(warp.Source, seed));
                case NoiseCombineSpec combine:
                    return new CombineNode(
                        combine.Operation,
                        Build(combine.A, seed),
                        Build(combine.B, seed),
                        combine.Amount,
                        combine.Mask == null ? null : Build(combine.Mask, seed));
                case NoiseScaleOffsetSpec scaleOffset:
                    return new ScaleOffsetNode(Build(scaleOffset.Source, seed), scaleOffset.Scale, scaleOffset.Offset);
                default:
                    throw new ArgumentException("unknown noise node " + spec.GetType().Name, nameof(spec));
            }
        }

        private abstract class Node
        {
            public abstract float Sample(float x, float y);

            public abstract float Sample(float x, float y, float z);
        }

        private sealed class NoiseNode : Node
        {
            private readonly FastNoiseLite _noise;

            public NoiseNode(FastNoiseLite noise)
            {
                _noise = noise;
            }

            public override float Sample(float x, float y)
            {
                return _noise.GetNoise(x, y);
            }

            public override float Sample(float x, float y, float z)
            {
                return _noise.GetNoise(x, y, z);
            }
        }

        private sealed class WarpNode : Node
        {
            private readonly FastNoiseLite _warp;
            private readonly Node _source;

            public WarpNode(FastNoiseLite warp, Node source)
            {
                _warp = warp;
                _source = source;
            }

            public override float Sample(float x, float y)
            {
                var warped = _warp.DomainWarp(new Vector2(x, y));
                return _source.Sample(warped.X, warped.Y);
            }

            public override float Sample(float x, float y, float z)
            {
                var warped = _warp.DomainWarp(new Vector3(x, y, z));
                return _source.Sample(warped.X, warped.Y, warped.Z);
            }
        }

        private sealed class CombineNode : Node
        {
            private readonly NoiseNodeKind _operation;
            private readonly Node _a;
            private readonly Node _b;
            private readonly float _amount;
            private readonly Node _mask;

            public CombineNode(NoiseNodeKind operation, Node a, Node b, float amount, Node mask)
            {
                _operation = operation;
                _a = a;
                _b = b;
                _amount = amount;
                _mask = mask;
            }

            public override float Sample(float x, float y)
            {
                var weight = _operation == NoiseNodeKind.Blend && _mask != null ? MaskWeight(_mask.Sample(x, y)) : _amount;
                return Combine(_a.Sample(x, y), _b.Sample(x, y), weight);
            }

            public override float Sample(float x, float y, float z)
            {
                var weight = _operation == NoiseNodeKind.Blend && _mask != null ? MaskWeight(_mask.Sample(x, y, z)) : _amount;
                return Combine(_a.Sample(x, y, z), _b.Sample(x, y, z), weight);
            }

            private static float MaskWeight(float mask)
            {
                var weight = (mask + 1f) * 0.5f;
                return weight < 0f ? 0f : weight > 1f ? 1f : weight;
            }

            private float Combine(float a, float b, float weight)
            {
                switch (_operation)
                {
                    case NoiseNodeKind.Add:
                        return a + b;
                    case NoiseNodeKind.Multiply:
                        return a * b;
                    case NoiseNodeKind.Min:
                        return Math.Min(a, b);
                    case NoiseNodeKind.Max:
                        return Math.Max(a, b);
                    default:
                        return a + ((b - a) * weight);
                }
            }
        }

        private sealed class ScaleOffsetNode : Node
        {
            private readonly Node _source;
            private readonly float _scale;
            private readonly float _offset;

            public ScaleOffsetNode(Node source, float scale, float offset)
            {
                _source = source;
                _scale = scale;
                _offset = offset;
            }

            public override float Sample(float x, float y)
            {
                return (_source.Sample(x, y) * _scale) + _offset;
            }

            public override float Sample(float x, float y, float z)
            {
                return (_source.Sample(x, y, z) * _scale) + _offset;
            }
        }
    }
}

using System;
using System.Collections.Generic;

namespace GameKit.Core
{
    public static class NoiseJson
    {
        // 節を 1 つ入れ子にするごとに object が 1 段深くなるので、JsonParser の既定の 8 段では 7 段の組み合わせしか書けない。
        public const int MaxDepth = 32;

        public const string SeedItem = "seed";
        public const string RootItem = "root";

        public const string TypeItem = "type";
        public const string FrequencyItem = "frequency";
        public const string SeedOffsetItem = "seedOffset";
        public const string Rotation3DItem = "rotation3D";
        public const string DistanceFunctionItem = "distanceFunction";
        public const string ReturnTypeItem = "returnType";
        public const string JitterItem = "jitter";

        public const string SourceItem = "source";
        public const string OctavesItem = "octaves";
        public const string LacunarityItem = "lacunarity";
        public const string GainItem = "gain";
        public const string WeightedStrengthItem = "weightedStrength";
        public const string PingPongStrengthItem = "pingPongStrength";

        public const string WarpTypeItem = "warpType";
        public const string AmplitudeItem = "amplitude";
        public const string FractalItem = "fractal";

        public const string AItem = "a";
        public const string BItem = "b";
        public const string AmountItem = "amount";
        public const string MaskItem = "mask";

        public const string ScaleItem = "scale";
        public const string OffsetItem = "offset";

        private const string _kind = "noise JSON";

        public static IReadOnlyList<string> ItemNames { get; } = new[] { SeedItem, RootItem };

        public static IReadOnlyList<string> BasisItemNames { get; } = new[] { TypeItem, FrequencyItem, SeedOffsetItem, Rotation3DItem };

        public static IReadOnlyList<string> CellularItemNames { get; } = new[]
        {
            TypeItem, FrequencyItem, SeedOffsetItem, Rotation3DItem, DistanceFunctionItem, ReturnTypeItem, JitterItem,
        };

        public static IReadOnlyList<string> FractalItemNames { get; } = new[]
        {
            TypeItem, SourceItem, OctavesItem, LacunarityItem, GainItem, WeightedStrengthItem,
        };

        public static IReadOnlyList<string> PingPongItemNames { get; } = new[]
        {
            TypeItem, SourceItem, OctavesItem, LacunarityItem, GainItem, WeightedStrengthItem, PingPongStrengthItem,
        };

        public static IReadOnlyList<string> WarpItemNames { get; } = new[]
        {
            TypeItem, SourceItem, WarpTypeItem, AmplitudeItem, FrequencyItem, FractalItem, OctavesItem, LacunarityItem, GainItem, SeedOffsetItem, Rotation3DItem,
        };

        public static IReadOnlyList<string> CombineItemNames { get; } = new[] { TypeItem, AItem, BItem };

        public static IReadOnlyList<string> BlendItemNames { get; } = new[] { TypeItem, AItem, BItem, AmountItem, MaskItem };

        public static IReadOnlyList<string> ScaleOffsetItemNames { get; } = new[] { TypeItem, SourceItem, ScaleItem, OffsetItem };

        private static IReadOnlyList<string> AnyNodeItemNames { get; } = new[]
        {
            TypeItem, FrequencyItem, SeedOffsetItem, Rotation3DItem, DistanceFunctionItem, ReturnTypeItem, JitterItem,
            SourceItem, OctavesItem, LacunarityItem, GainItem, WeightedStrengthItem, PingPongStrengthItem,
            WarpTypeItem, AmplitudeItem, FractalItem, AItem, BItem, AmountItem, MaskItem, ScaleItem, OffsetItem,
        };

        // ドメインワープのフラクタルを None にしたまま重ねの項目を書くと黙って効かないので、書いたら断る。
        private static readonly string[] _warpFractalItems = { OctavesItem, LacunarityItem, GainItem };

        public static IReadOnlyList<string> NodeItemNames(NoiseNodeKind kind)
        {
            switch (kind)
            {
                case NoiseNodeKind.OpenSimplex2:
                case NoiseNodeKind.Perlin:
                case NoiseNodeKind.Value:
                    return BasisItemNames;
                case NoiseNodeKind.Cellular:
                    return CellularItemNames;
                case NoiseNodeKind.FBm:
                case NoiseNodeKind.Ridged:
                    return FractalItemNames;
                case NoiseNodeKind.PingPong:
                    return PingPongItemNames;
                case NoiseNodeKind.DomainWarp:
                    return WarpItemNames;
                case NoiseNodeKind.Add:
                case NoiseNodeKind.Multiply:
                case NoiseNodeKind.Min:
                case NoiseNodeKind.Max:
                    return CombineItemNames;
                case NoiseNodeKind.Blend:
                    return BlendItemNames;
                case NoiseNodeKind.ScaleOffset:
                    return ScaleOffsetItemNames;
                default:
                    throw new ArgumentOutOfRangeException(nameof(kind), kind, "unknown noise node kind");
            }
        }

        public static NoiseSpec Parse(string text, string sourceName)
        {
            return SpecJsonReader.Read(text, sourceName, _kind, MaxDepth, ItemNames, fields =>
            {
                var seed = fields.ReadInt(SeedItem, NoiseSpec.DefaultSeed);
                var root = ReadNode(fields, fields.Require(RootItem), fields.ItemPath(RootItem));
                return new NoiseSpec(seed, root);
            });
        }

        private static NoiseNodeSpec ReadNode(ServerDataJson.Fields parent, JsonNode node, string path)
        {
            // 種類で書ける項目が違うので、まずどの節にもある項目だけで読んで種類を決め、その種類の項目で読み直す。
            var probe = new ServerDataJson.Fields(parent.Source, parent.Kind, node, path, AnyNodeItemNames, parent.Words);
            var kind = probe.ToEnum<NoiseNodeKind>(probe.ItemPath(TypeItem), probe.Require(TypeItem));
            var known = NodeItemNames(kind);
            var fields = new ServerDataJson.Fields(parent.Source, parent.Kind, node, path, known, parent.Words);

            switch (kind)
            {
                case NoiseNodeKind.OpenSimplex2:
                case NoiseNodeKind.Perlin:
                case NoiseNodeKind.Cellular:
                case NoiseNodeKind.Value:
                    return ReadBasis(fields, kind, known);
                case NoiseNodeKind.FBm:
                case NoiseNodeKind.Ridged:
                case NoiseNodeKind.PingPong:
                    return ReadFractal(fields, kind, known);
                case NoiseNodeKind.DomainWarp:
                    return ReadWarp(fields, known);
                case NoiseNodeKind.ScaleOffset:
                    return ReadScaleOffset(fields, known);
                default:
                    return ReadCombine(fields, kind, known);
            }
        }

        private static NoiseBasisSpec ReadBasis(ServerDataJson.Fields fields, NoiseNodeKind kind, IReadOnlyList<string> known)
        {
            var type = NoiseBasisSpec.TypeOf(kind);
            var frequency = fields.ReadFloat(FrequencyItem, NoiseBasisSpec.DefaultFrequency);
            var seedOffset = fields.ReadInt(SeedOffsetItem, 0);
            var rotation3D = fields.ReadEnum(Rotation3DItem, NoiseRotation3D.None);
            var distanceFunction = fields.ReadEnum(DistanceFunctionItem, NoiseBasisSpec.DefaultDistanceFunction);
            var returnType = fields.ReadEnum(ReturnTypeItem, NoiseBasisSpec.DefaultReturnType);
            var jitter = fields.ReadFloat(JitterItem, NoiseBasisSpec.DefaultJitter);
            return SpecJsonReader.Build(
                fields, known, () => new NoiseBasisSpec(type, frequency, seedOffset, rotation3D, distanceFunction, returnType, jitter));
        }

        private static NoiseFractalSpec ReadFractal(ServerDataJson.Fields fields, NoiseNodeKind kind, IReadOnlyList<string> known)
        {
            var type = NoiseFractalSpec.TypeOf(kind);
            var sourcePath = fields.ItemPath(SourceItem);
            var sourceNode = fields.Require(SourceItem);
            if (!(ReadNode(fields, sourceNode, sourcePath) is NoiseBasisSpec source))
            {
                throw fields.Invalid(sourcePath, sourceNode, "must be one of the noises OpenSimplex2, Perlin, Cellular, Value; a fractal layers one noise");
            }

            var octaves = fields.ReadInt(OctavesItem, NoiseFractalSpec.DefaultOctaves);
            var lacunarity = fields.ReadFloat(LacunarityItem, NoiseFractalSpec.DefaultLacunarity);
            var gain = fields.ReadFloat(GainItem, NoiseFractalSpec.DefaultGain);
            var weightedStrength = fields.ReadFloat(WeightedStrengthItem, NoiseFractalSpec.DefaultWeightedStrength);
            var pingPongStrength = fields.ReadFloat(PingPongStrengthItem, NoiseFractalSpec.DefaultPingPongStrength);
            return SpecJsonReader.Build(
                fields, known, () => new NoiseFractalSpec(type, source, octaves, lacunarity, gain, weightedStrength, pingPongStrength));
        }

        private static NoiseWarpSpec ReadWarp(ServerDataJson.Fields fields, IReadOnlyList<string> known)
        {
            var source = ReadNode(fields, fields.Require(SourceItem), fields.ItemPath(SourceItem));
            var warpType = fields.ReadEnum(WarpTypeItem, NoiseWarpSpec.DefaultWarpType);
            var amplitude = fields.ReadFloat(AmplitudeItem, NoiseWarpSpec.DefaultAmplitude);
            var frequency = fields.ReadFloat(FrequencyItem, NoiseWarpSpec.DefaultFrequency);
            var fractal = fields.ReadEnum(FractalItem, NoiseWarpFractalType.None);
            if (fractal == NoiseWarpFractalType.None)
            {
                foreach (var item in _warpFractalItems)
                {
                    if (fields.Has(item))
                    {
                        throw fields.Rejected(
                            fields.ItemPath(item), item + " only applies when " + FractalItem + " is Progressive or Independent");
                    }
                }
            }

            var octaves = fields.ReadInt(OctavesItem, NoiseWarpSpec.DefaultOctaves);
            var lacunarity = fields.ReadFloat(LacunarityItem, NoiseWarpSpec.DefaultLacunarity);
            var gain = fields.ReadFloat(GainItem, NoiseWarpSpec.DefaultGain);
            var seedOffset = fields.ReadInt(SeedOffsetItem, 0);
            var rotation3D = fields.ReadEnum(Rotation3DItem, NoiseRotation3D.None);
            return SpecJsonReader.Build(
                fields,
                known,
                () => new NoiseWarpSpec(source, warpType, amplitude, frequency, fractal, octaves, lacunarity, gain, seedOffset, rotation3D));
        }

        private static NoiseCombineSpec ReadCombine(ServerDataJson.Fields fields, NoiseNodeKind kind, IReadOnlyList<string> known)
        {
            var a = ReadNode(fields, fields.Require(AItem), fields.ItemPath(AItem));
            var b = ReadNode(fields, fields.Require(BItem), fields.ItemPath(BItem));
            var amount = fields.ReadFloat(AmountItem, NoiseCombineSpec.DefaultAmount);
            var maskNode = fields.Find(MaskItem);
            var mask = maskNode == null ? null : ReadNode(fields, maskNode, fields.ItemPath(MaskItem));
            if (mask != null && fields.Has(AmountItem))
            {
                throw fields.Rejected(fields.ItemPath(AmountItem), AmountItem + " is not used when " + MaskItem + " is given; leave one of them out");
            }

            return SpecJsonReader.Build(fields, known, () => new NoiseCombineSpec(kind, a, b, amount, mask));
        }

        private static NoiseScaleOffsetSpec ReadScaleOffset(ServerDataJson.Fields fields, IReadOnlyList<string> known)
        {
            var source = ReadNode(fields, fields.Require(SourceItem), fields.ItemPath(SourceItem));
            var scale = fields.ReadFloat(ScaleItem, NoiseScaleOffsetSpec.DefaultScale);
            var offset = fields.ReadFloat(OffsetItem, NoiseScaleOffsetSpec.DefaultOffset);
            return SpecJsonReader.Build(fields, known, () => new NoiseScaleOffsetSpec(source, scale, offset));
        }
    }
}

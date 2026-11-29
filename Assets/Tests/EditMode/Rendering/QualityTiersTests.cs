using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Project.Rendering.Tests
{
    public sealed class QualityTiersTests
    {
        private const string QualitySettingsPath = "ProjectSettings/QualitySettings.asset";
        private const string PerPlatformDefaultKey = "m_PerPlatformDefaultQuality:";
        private const string LodBiasKey = "lodBias:";

        private const int Low = 0;
        private const int High = 2;

        private static readonly string[] TierNames = { "Low", "Medium", "High", "Ultra" };
        // 既存の .meta の GUID を保つためファイル名を変えないので、Low は Mobile_*、High は PC_* のままにする。
        private static readonly string[] TierAssets = { "Mobile_RPAsset", "Medium_RPAsset", "PC_RPAsset", "Ultra_RPAsset" };
        private static readonly int[] TierMsaa = { 2, 2, 4, 4 };
        private static readonly float[] TierLodBias = { 1f, 1.5f, 2f, 2.5f };

        private static readonly string[] LowPlatforms =
        {
            "Android", "AndroidXR", "iPhone", "tvOS", "WebGL", "Lumin", "MetaQuest", "Stadia", "Server",
            "Windows Store Apps",
        };

        private static readonly string[] HighPlatforms =
        {
            "Standalone", "PS4", "PS5", "GameCoreScarlett", "GameCoreXboxOne", "XboxOne", "Nintendo Switch",
            "Nintendo Switch 2",
        };

        [Test]
        public void TheTiersAreLowMediumHighUltra()
        {
            Assert.That(QualitySettings.names, Is.EqualTo(TierNames));
        }

        [Test]
        public void EachTierUsesItsPipelineAsset()
        {
            for (var i = 0; i < TierNames.Length; i++)
            {
                Assert.That(
                    QualitySettings.GetRenderPipelineAssetAt(i),
                    Is.SameAs(RenderingAssets.LoadPipelineAsset(TierAssets[i])),
                    TierNames[i]);
            }
        }

        [Test]
        public void TheDefaultPipelineIsTheHighTierAsset()
        {
            Assert.That(
                GraphicsSettings.defaultRenderPipeline,
                Is.SameAs(RenderingAssets.LoadPipelineAsset(TierAssets[High])));
        }

        [Test]
        public void MsaaIsTwoTwoFourFour()
        {
            for (var i = 0; i < TierNames.Length; i++)
            {
                Assert.That(TierAsset(i).msaaSampleCount, Is.EqualTo(TierMsaa[i]), TierNames[i]);
            }
        }

        [Test]
        public void ShadowDistanceNeverShrinksGoingUpATier()
        {
            for (var i = 1; i < TierNames.Length; i++)
            {
                Assert.That(
                    TierAsset(i).shadowDistance,
                    Is.GreaterThanOrEqualTo(TierAsset(i - 1).shadowDistance),
                    $"{TierNames[i - 1]} -> {TierNames[i]}");
            }
        }

        [Test]
        public void UltraCastsShadowsFurtherThanHigh()
        {
            Assert.That(TierAsset(3).shadowDistance, Is.GreaterThan(TierAsset(High).shadowDistance));
        }

        [Test]
        public void LodBiasIsOneOneAndAHalfTwoTwoAndAHalf()
        {
            Assert.That(LodBiases(), Is.EqualTo(TierLodBias).Within(0.0001f));
        }

        [Test]
        public void MobileBrowserAndServerPlatformsDefaultToLow()
        {
            var defaults = PerPlatformDefaults();

            foreach (var platform in LowPlatforms)
            {
                Assert.That(defaults, Does.ContainKey(platform));
                Assert.That(defaults[platform], Is.EqualTo(Low), platform);
            }
        }

        [Test]
        public void DesktopAndConsolePlatformsDefaultToHigh()
        {
            var defaults = PerPlatformDefaults();

            foreach (var platform in HighPlatforms)
            {
                Assert.That(defaults, Does.ContainKey(platform));
                Assert.That(defaults[platform], Is.EqualTo(High), platform);
            }
        }

        [Test]
        public void EveryPlatformDefaultIsAnExistingTier()
        {
            foreach (var pair in PerPlatformDefaults())
            {
                Assert.That(pair.Value, Is.InRange(0, TierNames.Length - 1), pair.Key);
            }
        }

        private static UniversalRenderPipelineAsset TierAsset(int index)
        {
            var asset = QualitySettings.GetRenderPipelineAssetAt(index) as UniversalRenderPipelineAsset;
            Assert.That(asset, Is.Not.Null, $"{TierNames[index]} has no URP asset.");
            return asset;
        }

        // QualitySettings.lodBias は今の段の値しか返さず、段を切り替えて読むとエディターの段が変わったまま残るので、設定ファイルを読む。
        private static float[] LodBiases()
        {
            Assert.That(File.Exists(QualitySettingsPath), Is.True, QualitySettingsPath);

            var biases = new List<float>();
            foreach (var line in File.ReadAllLines(QualitySettingsPath))
            {
                var trimmed = line.Trim();
                if (!trimmed.StartsWith(LodBiasKey, StringComparison.Ordinal))
                {
                    continue;
                }

                var text = trimmed.Substring(LodBiasKey.Length).Trim();
                Assert.That(
                    float.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out var bias),
                    Is.True,
                    line);
                biases.Add(bias);
            }

            return biases.ToArray();
        }

        // QualitySettings にはプラットフォームごとの既定の段を読む公開 API が無いので、強制テキストで保存された設定ファイルを読む。
        private static Dictionary<string, int> PerPlatformDefaults()
        {
            Assert.That(File.Exists(QualitySettingsPath), Is.True, QualitySettingsPath);

            var defaults = new Dictionary<string, int>(StringComparer.Ordinal);
            var inBlock = false;
            foreach (var line in File.ReadAllLines(QualitySettingsPath))
            {
                if (!inBlock)
                {
                    inBlock = line.Trim() == PerPlatformDefaultKey;
                    continue;
                }

                // ブロックの項目は 4 つ下げで並ぶので、それより浅い行でブロックが終わる。
                if (!line.StartsWith("    ", StringComparison.Ordinal))
                {
                    break;
                }

                var colon = line.LastIndexOf(':');
                Assert.That(colon, Is.GreaterThan(0), line);
                var platform = line.Substring(0, colon).Trim();
                Assert.That(int.TryParse(line.Substring(colon + 1).Trim(), out var level), Is.True, line);
                defaults[platform] = level;
            }

            Assert.That(defaults, Is.Not.Empty, $"{PerPlatformDefaultKey} was not found in {QualitySettingsPath}.");
            return defaults;
        }
    }
}

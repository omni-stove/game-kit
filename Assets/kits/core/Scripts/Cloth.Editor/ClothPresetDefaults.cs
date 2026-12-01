using System;
using System.Collections.Generic;
using UnityEngine;

namespace GameKit.Cloth.Editor
{
    // Presets フォルダーのアセットが無いときにも同じ Id で作れるよう、既定の値だけをここに持つ。調整はアセットの側で行う。
    public static class ClothPresetDefaults
    {
        public const string SkirtId = "skirt";
        public const string HairId = "hair";
        public const string JacketId = "jacket";

        public const string SkirtNameKey = "cloth.preset.skirt";
        public const string HairNameKey = "cloth.preset.hair";
        public const string JacketNameKey = "cloth.preset.jacket";

        public const float SkirtPinThreshold = 0.05f;
        public const float SkirtPinFalloff = 0.3f;
        public const float SkirtBendCompliance = 0.0005f;
        public const float SkirtMaxDistance = 0.25f;
        public const float SkirtThickness = 0.01f;

        public const float HairPinThreshold = 0.1f;
        public const float HairPinFalloff = 0.4f;
        public const float HairBendCompliance = 0.00005f;
        public const float HairShapeCompliance = 0.002f;
        public const float HairDamping = 0.1f;
        public const float HairMaxDistance = 0.3f;
        public const float HairThickness = 0.005f;

        public const float JacketPinThreshold = 0.4f;
        public const float JacketPinFalloff = 0.2f;
        public const float JacketShapeCompliance = 0.0005f;
        public const float JacketDamping = 0.08f;
        public const float JacketMaxDistance = 0.1f;
        public const float JacketThickness = 0.015f;

        public static readonly IReadOnlyList<string> Ids = new[] { SkirtId, HairId, JacketId };

        public static bool Has(string id)
        {
            foreach (var known in Ids)
            {
                if (known == id)
                {
                    return true;
                }
            }

            return false;
        }

        public static ClothPreset Create(string id)
        {
            var preset = ScriptableObject.CreateInstance<ClothPreset>();
            switch (id)
            {
                case SkirtId:
                    Fill(preset, SkirtId, SkirtNameKey, ClothPinRule.Height, SkirtPinThreshold, SkirtPinFalloff);
                    preset.Motion.BendCompliance = SkirtBendCompliance;
                    preset.Motion.MaxDistance = SkirtMaxDistance;
                    preset.Collision.Thickness = SkirtThickness;
                    break;
                case HairId:
                    Fill(preset, HairId, HairNameKey, ClothPinRule.BoneDistance, HairPinThreshold, HairPinFalloff);
                    preset.Motion.BendCompliance = HairBendCompliance;
                    preset.Motion.ShapeCompliance = HairShapeCompliance;
                    preset.Motion.Damping = HairDamping;
                    preset.Motion.MaxDistance = HairMaxDistance;
                    preset.Collision.Thickness = HairThickness;
                    break;
                case JacketId:
                    Fill(preset, JacketId, JacketNameKey, ClothPinRule.Height, JacketPinThreshold, JacketPinFalloff);
                    preset.Motion.ShapeCompliance = JacketShapeCompliance;
                    preset.Motion.Damping = JacketDamping;
                    preset.Motion.MaxDistance = JacketMaxDistance;
                    preset.Collision.Thickness = JacketThickness;
                    break;
                default:
                    UnityEngine.Object.DestroyImmediate(preset);
                    throw new ArgumentException($"there is no default cloth preset '{id}'", nameof(id));
            }

            return preset;
        }

        private static void Fill(ClothPreset preset, string id, string nameKey, ClothPinRule rule, float threshold, float falloff)
        {
            preset.name = id;
            preset.Id = id;
            preset.DisplayNameKey = nameKey;
            preset.Pin.Rule = rule;
            preset.Pin.Threshold = threshold;
            preset.Pin.Falloff = falloff;
        }
    }
}

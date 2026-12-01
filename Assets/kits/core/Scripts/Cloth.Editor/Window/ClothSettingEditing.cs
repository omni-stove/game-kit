using System;
using System.Collections.Generic;
using UnityEditor;

namespace GameKit.Cloth.Editor
{
    // ウィンドウを開かずにテストやほかのツールからも同じ編集を Undo に載せて行えるよう、UI から分けて置く。
    public static class ClothSettingEditing
    {
        public const string AddPartUndo = "Add Cloth Part";
        public const string RemovePartUndo = "Remove Cloth Part";
        public const string RenamePartUndo = "Rename Cloth Part";
        public const string PaintRangeUndo = "Paint Cloth Range";
        public const string PaintPinsUndo = "Paint Cloth Pins";
        public const string RepaintPinsUndo = "Repaint Cloth Pins From Preset";
        public const string CollidersUndo = "Change Cloth Colliders";
        public const string IdSeparator = "_";
        public const int FirstDuplicateNumber = 2;

        public static int AddPart(ClothSetting setting, string presetId)
        {
            var preset = ClothPresetLibrary.Find(presetId);
            try
            {
                return AddPart(setting, preset);
            }
            finally
            {
                ClothSettingFactory.Release(preset);
            }
        }

        public static int AddPart(ClothSetting setting, ClothPreset preset)
        {
            var mesh = RequireMesh(setting);
            if (preset == null)
            {
                throw new ArgumentNullException(nameof(preset));
            }

            preset.Validate();
            var part = new ClothPart(UniqueId(IdsOf(setting), preset.Id));
            preset.ApplyTo(part);
            part.SetPinWeights(ClothPinPainter.Paint(mesh, preset.Pin));

            var parts = new List<ClothPart>(setting.Parts) { part };
            Undo.RecordObject(setting, AddPartUndo);
            setting.SetParts(parts);
            EditorUtility.SetDirty(setting);
            return parts.Count - 1;
        }

        public static void RemovePart(ClothSetting setting, int index)
        {
            RequirePart(setting, index);
            var parts = new List<ClothPart>(setting.Parts);
            parts.RemoveAt(index);
            Undo.RecordObject(setting, RemovePartUndo);
            setting.SetParts(parts);
            EditorUtility.SetDirty(setting);
        }

        // 焼いた結果は古い Id のまま残るので、保存で焼き直すまで部位は焼かれていない扱いになる。
        public static void RenamePart(ClothSetting setting, int index, string id)
        {
            var part = RequirePart(setting, index);
            if (string.IsNullOrEmpty(id))
            {
                throw new ArgumentException("a cloth part needs an id", nameof(id));
            }

            if (part.Id == id)
            {
                return;
            }

            for (var i = 0; i < setting.Parts.Count; i++)
            {
                if (i != index && setting.Parts[i] != null && setting.Parts[i].Id == id)
                {
                    throw new ArgumentException($"cloth setting '{setting.name}' already has a part '{id}'", nameof(id));
                }
            }

            Undo.RecordObject(setting, RenamePartUndo);
            part.Id = id;
            EditorUtility.SetDirty(setting);
        }

        public static float[] GetWeights(ClothSetting setting, int index, ClothPaintLayer layer)
        {
            var part = RequirePart(setting, index);
            var vertexCount = RequireMesh(setting).vertexCount;
            try
            {
                return ClothBrush.Expand(WeightsOf(part, layer), vertexCount, ClothPart.FreeWeight);
            }
            catch (InvalidOperationException e)
            {
                throw new InvalidOperationException($"cloth setting '{setting.name}' part '{part.Id}' {layer}: {e.Message}", e);
            }
        }

        public static void SetWeights(ClothSetting setting, int index, ClothPaintLayer layer, IReadOnlyList<float> weights)
        {
            var part = RequirePart(setting, index);
            if (weights == null)
            {
                throw new ArgumentNullException(nameof(weights));
            }

            var vertexCount = RequireMesh(setting).vertexCount;
            if (weights.Count != vertexCount)
            {
                throw new ArgumentException($"{weights.Count} weights for the {vertexCount} vertices of the mesh", nameof(weights));
            }

            switch (layer)
            {
                case ClothPaintLayer.Range:
                    Undo.RecordObject(setting, PaintRangeUndo);
                    part.SetSimulationWeights(weights);
                    break;
                case ClothPaintLayer.Pin:
                    Undo.RecordObject(setting, PaintPinsUndo);
                    part.SetPinWeights(weights);
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(layer), layer, "is not a paint layer");
            }

            EditorUtility.SetDirty(setting);
        }

        public static void RepaintPins(ClothSetting setting, int index, string presetId)
        {
            var part = RequirePart(setting, index);
            var mesh = RequireMesh(setting);
            var preset = ClothPresetLibrary.Find(presetId);
            try
            {
                preset.Validate();
                var weights = ClothPinPainter.Paint(mesh, preset.Pin);
                Undo.RecordObject(setting, RepaintPinsUndo);
                part.SetPinWeights(weights);
                EditorUtility.SetDirty(setting);
            }
            finally
            {
                ClothSettingFactory.Release(preset);
            }
        }

        public static void SetColliderUse(ClothSetting setting, int index, string colliderId, bool use)
        {
            var part = RequirePart(setting, index);
            var ids = ClothColliderChoices.Toggle(part.Collision.ColliderIds, colliderId, use);
            Undo.RecordObject(setting, CollidersUndo);
            part.Collision.SetColliderIds(ids);
            EditorUtility.SetDirty(setting);
        }

        public static void Save(ClothSetting setting)
        {
            ClothCookMenu.Cook(setting);
            if (EditorUtility.IsPersistent(setting))
            {
                AssetDatabase.SaveAssetIfDirty(setting);
            }
        }

        public static string UniqueId(IEnumerable<string> existing, string baseId)
        {
            if (string.IsNullOrEmpty(baseId))
            {
                throw new ArgumentException("a cloth part id is empty", nameof(baseId));
            }

            var taken = new HashSet<string>(existing ?? Array.Empty<string>(), StringComparer.Ordinal);
            if (!taken.Contains(baseId))
            {
                return baseId;
            }

            for (var number = FirstDuplicateNumber; ; number++)
            {
                var candidate = baseId + IdSeparator + number;
                if (!taken.Contains(candidate))
                {
                    return candidate;
                }
            }
        }

        public static List<string> IdsOf(ClothSetting setting)
        {
            if (setting == null)
            {
                throw new ArgumentNullException(nameof(setting));
            }

            var ids = new List<string>();
            foreach (var part in setting.Parts)
            {
                ids.Add(part?.Id ?? string.Empty);
            }

            return ids;
        }

        private static IReadOnlyList<float> WeightsOf(ClothPart part, ClothPaintLayer layer)
        {
            switch (layer)
            {
                case ClothPaintLayer.Range:
                    return part.SimulationWeights;
                case ClothPaintLayer.Pin:
                    return part.PinWeights;
                default:
                    throw new ArgumentOutOfRangeException(nameof(layer), layer, "is not a paint layer");
            }
        }

        private static UnityEngine.Mesh RequireMesh(ClothSetting setting)
        {
            if (setting == null)
            {
                throw new ArgumentNullException(nameof(setting));
            }

            return setting.Mesh != null
                ? setting.Mesh
                : throw new InvalidOperationException($"cloth setting '{setting.name}' has no mesh; set one before editing parts");
        }

        private static ClothPart RequirePart(ClothSetting setting, int index)
        {
            if (setting == null)
            {
                throw new ArgumentNullException(nameof(setting));
            }

            if (index < 0 || index >= setting.Parts.Count)
            {
                throw new ArgumentOutOfRangeException(nameof(index), index, $"cloth setting '{setting.name}' has {setting.Parts.Count} parts");
            }

            return setting.Parts[index] ?? throw new InvalidOperationException($"cloth setting '{setting.name}' part {index} is empty");
        }
    }
}

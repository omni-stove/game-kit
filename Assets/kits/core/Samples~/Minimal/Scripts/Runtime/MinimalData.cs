using System;
using GameKit.Core;
using GameKit.Runtime;
using UnityEngine;

namespace GameKit.Samples.Minimal
{
    // 調整値の誤りで遊べなくならないよう、どの JSON も読めなければ既定値で続けて誤りの場所をログに残す。
    public static class MinimalData
    {
        public const string LogTag = MinimalTexts.LogTag;

        public static TextAsset Load(AssetOverride<TextAsset> fromScene, string resourcePath)
        {
            return fromScene.Resolve(() => Resources.Load<TextAsset>(resourcePath));
        }

        public static T Read<T>(TextAsset asset, string resourcePath, Func<string, string, T> parse, T fallback)
        {
            return Read(asset != null ? asset.text : null, asset != null ? asset.name : resourcePath, resourcePath, parse, fallback);
        }

        public static T Read<T>(string text, string sourceName, string resourcePath, Func<string, string, T> parse, T fallback)
        {
            if (parse == null)
            {
                throw new ArgumentNullException(nameof(parse));
            }

            if (text == null)
            {
                Debug.LogError($"{LogTag} no data at Resources/{resourcePath}.json; using the built-in defaults");
                return fallback;
            }

            try
            {
                return parse(text, sourceName ?? resourcePath);
            }
            catch (TuningJsonException e)
            {
                Debug.LogError($"{LogTag} {e.Message}; using the built-in defaults");
                return fallback;
            }
        }

        public static FactionTable ReadFactions(string text, string sourceName)
        {
            return Read(text, sourceName, MinimalResources.FactionsPath, FactionJson.Parse, MinimalFactions.Default);
        }

        public static HitStopSpec ReadHitStop(string text, string sourceName)
        {
            return Read(text, sourceName, MinimalResources.HitStopPath, HitStopJson.Parse, HitStopSpec.Default);
        }

        // 既定の表は空なので、読めないと Enter のやり直しは切り替えの流れを通らずにその場で始め直す。
        public static SceneTransitionSpec ReadSceneTransition(string text, string sourceName)
        {
            return Read(text, sourceName, MinimalResources.SceneTransitionPath, SceneTransitionJson.Parse, SceneTransitionSpec.Default);
        }

        public static ButtonGlyphSpec ReadButtonGlyphs(string text, string sourceName)
        {
            return Read(text, sourceName, MinimalResources.ButtonGlyphsPath, ButtonGlyphJson.Parse, ButtonGlyphSpec.Default);
        }

        // 音量の既定は保存と同じ形の JSON で書き、保存が無いときや保存に欠けた値があるときに使う。
        public static VolumeSettings ReadVolumeDefaults(string text, string sourceName)
        {
            if (text == null)
            {
                Debug.LogError($"{LogTag} no data at Resources/{MinimalResources.VolumePath}.json; using the built-in defaults");
                return VolumeSettings.Default;
            }

            var settings = VolumeSettings.FromJson(text, VolumeSettings.Default, out var problems);
            foreach (var problem in problems)
            {
                Debug.LogWarning($"{LogTag} volume defaults '{sourceName ?? MinimalResources.VolumePath}': {problem}");
            }

            return settings;
        }
    }
}

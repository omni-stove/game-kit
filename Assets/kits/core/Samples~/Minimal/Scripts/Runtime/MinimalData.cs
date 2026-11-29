using System;
using System.Collections.Generic;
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

        public static AutoPauseSpec ReadAutoPause(string text, string sourceName)
        {
            return Read(text, sourceName, MinimalResources.AutoPausePath, AutoPauseJson.Parse, AutoPauseSpec.Default);
        }

        public static IReadOnlyList<TeamPalette> ReadPalettes(string text, string sourceName)
        {
            return Read(text, sourceName, MinimalResources.PalettesPath, TeamPaletteJson.Parse, TeamPalette.All);
        }

        public static TouchControlsSpec ReadTouchControls(string text, string sourceName)
        {
            return Read(text, sourceName, MinimalResources.TouchControlsPath, TouchControlsJson.Parse, TouchControlsSpec.Default);
        }

        // 読めないときの既定は文書の無い表で、何も尋ねない代わりに同意を待つ機能 (テレメトリ・クラウドセーブ) はどれも動かない。
        public static ConsentSpec ReadConsent(string text, string sourceName)
        {
            return Read(text, sourceName, MinimalResources.ConsentPath, ConsentJson.Parse, ConsentSpec.Empty);
        }

        public static TimeOfDaySpec ReadTimeOfDay(string text, string sourceName)
        {
            return Read(text, sourceName, MinimalResources.TimeOfDayPath, TimeOfDayJson.Parse, TimeOfDaySpec.Default);
        }

        public static LoadingHintSpec ReadLoadingHints(string text, string sourceName)
        {
            return Read(text, sourceName, MinimalResources.LoadingHintsPath, LoadingHintJson.Parse, LoadingHintSpec.Default);
        }

        public static PlatformOwnershipSpec ReadOwnership(string text, string sourceName)
        {
            return Read(text, sourceName, MinimalResources.OwnershipPath, PlatformOwnershipJson.Parse, PlatformOwnershipSpec.Default);
        }

        public static ChallengeSpec ReadChallenges(string text, string sourceName)
        {
            return Read(text, sourceName, MinimalResources.ChallengesPath, ChallengeJson.Parse, ChallengeSpec.Default);
        }

        // 既定の送り先は手元のファイルだが、同意が無いうちは TelemetryRecorder がファイルも作らない。
        public static TelemetrySpec ReadTelemetry(string text, string sourceName)
        {
            return Read(text, sourceName, MinimalResources.TelemetryPath, TelemetryJson.Parse, TelemetrySpec.Default);
        }

        // カットには既定の中身が無いので、読めなければ null を返し、カットを流さずに試合を始めさせる。
        public static CutsceneSpec ReadCutscene(string text, string sourceName)
        {
            if (text == null)
            {
                Debug.LogError($"{LogTag} no data at Resources/{MinimalResources.CutscenePath}.json; starting the round without a cutscene");
                return null;
            }

            try
            {
                return CutsceneJson.Parse(text, sourceName ?? MinimalResources.CutscenePath);
            }
            catch (TuningJsonException e)
            {
                Debug.LogError($"{LogTag} {e.Message}; starting the round without a cutscene");
                return null;
            }
        }

        public static MinimalCutsceneAnchors ReadCutsceneAnchors(string text, string sourceName)
        {
            return Read(text, sourceName, MinimalResources.CutsceneAnchorsPath, MinimalCutsceneAnchorsJson.Parse, MinimalCutsceneAnchors.Empty);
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

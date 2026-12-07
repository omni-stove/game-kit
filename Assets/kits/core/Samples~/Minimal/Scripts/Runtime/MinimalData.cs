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

        // カットには既定の中身が無いので、読めなければ空の一覧を返す。ストーリーはそのカットを呼べずに読めなくなり、試合をすぐ始める。
        public static CutsceneCatalog ReadCutscenes(string text, string sourceName)
        {
            if (text == null)
            {
                Debug.LogError($"{LogTag} no data at Resources/{MinimalResources.CutscenePath}.json; starting the round without the opening story");
                return CutsceneCatalog.Empty;
            }

            try
            {
                return CutsceneCatalogJson.Parse(text, sourceName ?? MinimalResources.CutscenePath);
            }
            catch (TuningJsonException e)
            {
                Debug.LogError($"{LogTag} {e.Message}; starting the round without the opening story");
                return CutsceneCatalog.Empty;
            }
        }

        // ストーリーにも既定の中身が無いので、読めなければ null を返し、ストーリーを流さずに試合を始めさせる。
        public static StoryScript ReadOpeningStory(string text, string sourceName, CutsceneCatalog cutscenes)
        {
            if (cutscenes == null)
            {
                throw new ArgumentNullException(nameof(cutscenes));
            }

            if (text == null)
            {
                Debug.LogError($"{LogTag} no data at Resources/{MinimalResources.OpeningStoryPath}.json; starting the round without the opening story");
                return null;
            }

            var source = sourceName ?? MinimalResources.OpeningStoryPath;
            StoryScriptSpec spec;
            try
            {
                spec = StoryScriptJson.Parse(text, source, MinimalOpening.Commands(cutscenes));
            }
            catch (Exception e) when (e is TuningJsonException || e is ArgumentException)
            {
                Debug.LogError($"{LogTag} {e.Message}; starting the round without the opening story");
                return null;
            }

            var script = spec.Find(MinimalOpening.ScriptId);
            if (script == null)
            {
                Debug.LogError($"{LogTag} '{source}' has no script '{MinimalOpening.ScriptId}'; starting the round without the opening story");
            }

            return script;
        }

        // 読めないときもキットの既定 (時間を止める) にせず、サンプルの JSON と同じく止めない扱いにする。試合の前に流すので止める動きがまだ無いため。
        public static StoryCutsceneSpec ReadStoryCutscene(string text, string sourceName)
        {
            return Read(text, sourceName, MinimalResources.StoryCutscenePath, StoryCutsceneJson.Parse, MinimalOpening.DefaultStoryCutscene);
        }

        public static MinimalCutsceneAnchors ReadCutsceneAnchors(string text, string sourceName)
        {
            return Read(text, sourceName, MinimalResources.CutsceneAnchorsPath, MinimalCutsceneAnchorsJson.Parse, MinimalCutsceneAnchors.Empty);
        }

        public static MinimalItems ReadItems(string text, string sourceName)
        {
            return Read(text, sourceName, MinimalResources.ItemsPath, MinimalItemsJson.Parse, MinimalItems.Empty);
        }

        public static EquipmentSpec ReadEquipment(string text, string sourceName)
        {
            return Read(text, sourceName, MinimalResources.EquipmentPath, EquipmentJson.Parse, EquipmentSpec.Default);
        }

        public static RecipeSpec ReadRecipes(string text, string sourceName)
        {
            return Read(text, sourceName, MinimalResources.RecipesPath, RecipeJson.Parse, RecipeSpec.Default);
        }

        public static CodexSpec ReadCodex(string text, string sourceName)
        {
            return Read(text, sourceName, MinimalResources.CodexPath, CodexJson.Parse, CodexSpec.Default);
        }

        public static FastTravelSpec ReadFastTravel(string text, string sourceName)
        {
            return Read(text, sourceName, MinimalResources.FastTravelPath, FastTravelJson.Parse, FastTravelSpec.Default);
        }

        public static MapRevealSpec ReadMapReveal(string text, string sourceName)
        {
            return Read(text, sourceName, MinimalResources.MapRevealPath, MapRevealJson.Parse, MapRevealSpec.Default);
        }

        public static ScreenEffectSpec ReadScreenEffects(string text, string sourceName)
        {
            return Read(text, sourceName, MinimalResources.ScreenEffectsPath, ScreenEffectJson.Parse, ScreenEffectSpec.Default);
        }

        // 1 つずつは読めても、持ち物・装備・レシピ・調整値が互いに食い違うと回を作れないので、そのときは持ち物から既定 (無し) に戻す。
        public static MinimalContent CheckContent(MinimalSpec spec, FactionTable factions, MinimalContent content)
        {
            if (spec == null)
            {
                throw new ArgumentNullException(nameof(spec));
            }

            if (content == null)
            {
                throw new ArgumentNullException(nameof(content));
            }

            try
            {
                var game = new MinimalGame(spec, factions, content);
                foreach (var recipe in content.Recipes.Recipes)
                {
                    var check = game.Crafting.Check(recipe, recipe.StationId);
                    if (check == CraftResult.UnknownItem)
                    {
                        throw new ArgumentException("the recipe '" + recipe.Id + "' uses an item that is not in the items or is not the trophy");
                    }
                }

                return content;
            }
            catch (ArgumentException e)
            {
                Debug.LogError(
                    $"{LogTag} the items ({MinimalResources.ItemsPath}), equipment ({MinimalResources.EquipmentPath}) and recipes ({MinimalResources.RecipesPath}) do not fit: {e.Message}; playing without them");
                return MinimalContent.Empty;
            }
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

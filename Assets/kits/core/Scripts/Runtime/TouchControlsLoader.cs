using System;
using GameKit.Core;
using UnityEngine;

namespace GameKit.Runtime
{
    public static class TouchControlsLoader
    {
        // ゲームの中身に入れた JSON を先に使い、空なら Resources/Tuning/touch-controls を読む。
        // 読めない表で起動を止めず、既定の並べ方で遊べるようにするため、例外を投げずに既定の表を返す。
        public static TouchControlsSpec LoadSpec(TextAsset fromContent)
        {
            return LoadSpec(fromContent, Resources.Load<TextAsset>);
        }

        // Resources を読まずに確かめられるよう、読み方を差し替えられる形も出す。
        public static TouchControlsSpec LoadSpec(TextAsset fromContent, Func<string, TextAsset> fromResources)
        {
            var asset = CatalogLoader.Load(() => fromContent, TouchControlsJson.ResourcePath, fromResources);
            if (asset == null)
            {
                return TouchControlsSpec.Default;
            }

            return ReadSpec(asset.text, asset.name);
        }

        public static TouchControlsSpec ReadSpec(string text, string sourceName)
        {
            if (text == null)
            {
                return TouchControlsSpec.Default;
            }

            try
            {
                return TouchControlsJson.Parse(text, sourceName);
            }
            catch (TuningJsonException e)
            {
                Debug.LogWarning(TouchControlsLog.Unreadable(sourceName, e.Message));
                return TouchControlsSpec.Default;
            }
        }
    }
}

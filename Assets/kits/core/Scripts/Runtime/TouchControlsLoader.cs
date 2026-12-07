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
            var source = TuningAssets.Read(fromContent, TouchControlsJson.ResourcePath);
            return ReadSpec(source.Text, source.Name);
        }

        // Resources を読まずに確かめられるよう、読み方を差し替えられる形も出す。
        public static TouchControlsSpec LoadSpec(TextAsset fromContent, Func<string, TextAsset> fromResources)
        {
            var source = TuningAssets.Read(fromContent, TouchControlsJson.ResourcePath, fromResources);
            return ReadSpec(source.Text, source.Name);
        }

        public static TouchControlsSpec ReadSpec(string text, string sourceName)
        {
            return TuningAssets.ReadOr(
                text, sourceName, TouchControlsJson.Parse, TouchControlsSpec.Default, message => Debug.LogWarning(TouchControlsLog.Unreadable(sourceName, message)));
        }
    }
}

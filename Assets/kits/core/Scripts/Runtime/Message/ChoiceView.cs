using System;
using System.Collections.Generic;
using GameKit.Core;
using UnityEngine;

namespace GameKit.Runtime
{
    // 選択肢の見た目 (uGUI・UI Toolkit・TextMeshPro) はゲームごとに違うので、Prefab に付けたこの部品だけをゲームから呼ぶ。
    // 受け取るのは TextLookup で引いた後の文で、どれをいつ見せるかはゲームが決める。
    public abstract class ChoiceView : MonoBehaviour
    {
        // 選択肢 (StoryOption) の文のキーを text で引いて、Show に渡す並びにする。
        public static string[] TextsOf(IReadOnlyList<StoryOption> options, TextLookup text)
        {
            if (options == null)
            {
                throw new ArgumentNullException(nameof(options));
            }

            if (text == null)
            {
                throw new ArgumentNullException(nameof(text));
            }

            var texts = new string[options.Count];
            for (var i = 0; i < texts.Length; i++)
            {
                texts[i] = text.Get(options[i].LineKey);
            }

            return texts;
        }

        // selected は options の中の今指している番号
        public abstract void Show(IReadOnlyList<string> options, int selected);

        public abstract void Hide();
    }
}

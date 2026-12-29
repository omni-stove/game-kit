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
        // 選択肢 (StoryOption) の文のキーを text で引いて、Show に渡す並びにする。ルビの記法は除く。
        public static string[] TextsOf(IReadOnlyList<StoryOption> options, TextLookup text)
        {
            return BodiesOf(RubyTextsOf(options, text));
        }

        public static RubyText[] RubyTextsOf(IReadOnlyList<StoryOption> options, TextLookup text)
        {
            if (options == null)
            {
                throw new ArgumentNullException(nameof(options));
            }

            if (text == null)
            {
                throw new ArgumentNullException(nameof(text));
            }

            var texts = new RubyText[options.Count];
            for (var i = 0; i < texts.Length; i++)
            {
                texts[i] = RubyText.Parse(text.Get(options[i].LineKey));
            }

            return texts;
        }

        // selected は options の中の今指している番号
        public abstract void Show(IReadOnlyList<string> options, int selected);

        // StoryChoicePresenter はこちらを呼ぶ。abstract にしないのは、ルビを出さない部品が今のまま文だけを受け取れるようにするため。
        public virtual void ShowRuby(IReadOnlyList<RubyText> options, int selected)
        {
            Show(BodiesOf(options), selected);
        }

        public abstract void Hide();

        private static string[] BodiesOf(IReadOnlyList<RubyText> texts)
        {
            if (texts == null)
            {
                throw new ArgumentNullException(nameof(texts));
            }

            var bodies = new string[texts.Count];
            for (var i = 0; i < bodies.Length; i++)
            {
                bodies[i] = (texts[i] ?? RubyText.Empty).Body;
            }

            return bodies;
        }
    }
}

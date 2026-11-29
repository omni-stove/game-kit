using System;
using System.Collections.Generic;

namespace GameKit.Core
{
    // 文そのものではなく TextLookup のキーを持つのは、言語を切り替えたときに同じヒントを新しい言語で出し直せるようにするため。
    public sealed class LoadingHint
    {
        public const float DefaultWeight = 1f;

        // タグの無いヒントはどの条件でも出せる、という既定にする。
        public static IReadOnlyList<string> DefaultTags { get; } = Array.Empty<string>();

        public LoadingHint(string textKey, IReadOnlyList<string> tags = null, float weight = DefaultWeight)
        {
            TextKey = SpecLists.Id(textKey, nameof(textKey));
            Tags = tags == null ? DefaultTags : CopyTags(tags);
            Weight = SpecGuard.PositiveFinite(weight, nameof(weight));
        }

        public string TextKey { get; }

        // 書いたタグがすべて今の条件に入っているときだけ出す。どれか一つで出すと、「このマップの初心者向け」のように条件を重ねて絞れなくなるため。
        public IReadOnlyList<string> Tags { get; }

        public float Weight { get; }

        public bool Matches(ISet<string> activeTags)
        {
            if (activeTags == null)
            {
                throw new ArgumentNullException(nameof(activeTags));
            }

            foreach (var tag in Tags)
            {
                if (!activeTags.Contains(tag))
                {
                    return false;
                }
            }

            return true;
        }

        // 渡された一覧をそのまま持たないのは、渡した側が後で書き換えると出す条件まで変わってしまうため。
        private static string[] CopyTags(IReadOnlyList<string> tags)
        {
            var copy = new string[tags.Count];
            for (var i = 0; i < copy.Length; i++)
            {
                copy[i] = SpecLists.Id(tags[i], nameof(tags));
            }

            return copy;
        }
    }
}

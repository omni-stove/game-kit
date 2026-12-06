using System;
using System.Collections.Generic;

namespace GameKit.Core
{
    // 枠に入る値の 1 つ。ゲームは Id で受け取り、読みと別名は声と照らし合わせるためだけに使う。
    public sealed class VoiceCandidate
    {
        public VoiceCandidate(string id, string reading, IReadOnlyList<string> aliases = null)
        {
            Id = SpecLists.Id(id, nameof(id));
            if (reading == null)
            {
                throw new ArgumentNullException(nameof(reading));
            }

            Reading = reading;
            var list = new List<string>();
            var forms = new List<string>();
            AddForm(forms, reading, nameof(reading));
            foreach (var alias in aliases ?? Array.Empty<string>())
            {
                if (alias == null)
                {
                    throw new ArgumentException(nameof(aliases) + " must not contain null", nameof(aliases));
                }

                list.Add(alias);
                AddForm(forms, alias, nameof(aliases));
            }

            Aliases = list.AsReadOnly();
            Forms = forms.AsReadOnly();
        }

        public string Id { get; }

        public string Reading { get; }

        public IReadOnlyList<string> Aliases { get; }

        // 読みと別名を VoiceText.Normalize でそろえたもの。同じ形になった別名は 1 つにまとめる。
        public IReadOnlyList<string> Forms { get; }

        private static void AddForm(List<string> forms, string text, string paramName)
        {
            var form = VoiceText.Normalize(text);
            if (form.Length == 0)
            {
                throw new ArgumentException(paramName + " must have a letter or digit after normalizing: '" + text + "'", paramName);
            }

            if (!forms.Contains(form))
            {
                forms.Add(form);
            }
        }
    }
}

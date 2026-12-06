using System;
using System.Collections.Generic;

namespace GameKit.Core
{
    // 言い回しの中で <id> と書いて、どれを言っても同じとみなす言い換えの一覧。
    public sealed class VoiceWordSpec
    {
        public VoiceWordSpec(string id, IReadOnlyList<string> forms)
        {
            Id = SpecLists.Id(id, nameof(id));
            if (forms == null)
            {
                throw new ArgumentNullException(nameof(forms));
            }

            var written = new List<string>(forms.Count);
            var normalized = new List<string>(forms.Count);
            foreach (var form in forms)
            {
                if (form == null)
                {
                    throw new ArgumentException(nameof(forms) + " must not contain null", nameof(forms));
                }

                var folded = VoiceText.Normalize(form);
                if (folded.Length == 0)
                {
                    throw new ArgumentException(nameof(forms) + " of the word '" + Id + "' must have a letter or digit after normalizing: '" + form + "'", nameof(forms));
                }

                written.Add(form);
                if (!normalized.Contains(folded))
                {
                    normalized.Add(folded);
                }
            }

            if (normalized.Count == 0)
            {
                throw new ArgumentException(nameof(forms) + " of the word '" + Id + "' must not be empty", nameof(forms));
            }

            Forms = written.AsReadOnly();
            NormalizedForms = normalized.AsReadOnly();
        }

        public string Id { get; }

        public IReadOnlyList<string> Forms { get; }

        public IReadOnlyList<string> NormalizedForms { get; }
    }
}

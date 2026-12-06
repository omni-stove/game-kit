using System;
using System.Collections.Generic;
using System.Text;

namespace GameKit.Core
{
    // 言い回しの型。{枠の Id} は枠の値、<言い換えの Id> は言い換えのどれか、それ以外は書いたとおりの文字を表す。
    // 文字は VoiceText.Normalize でそろえるので、句読点や空白は書いても書かなくても同じになる。
    public sealed class VoicePattern
    {
        public const char SlotOpen = '{';
        public const char SlotClose = '}';
        public const char WordOpen = '<';
        public const char WordClose = '>';

        private static readonly char[] _brackets = { SlotOpen, SlotClose, WordOpen, WordClose };

        private VoicePattern(string source, IReadOnlyList<VoicePatternPart> parts, IReadOnlyList<string> slotIds, IReadOnlyList<string> wordIds)
        {
            Source = source;
            Parts = parts;
            SlotIds = slotIds;
            WordIds = wordIds;
        }

        public string Source { get; }

        public IReadOnlyList<VoicePatternPart> Parts { get; }

        public IReadOnlyList<string> SlotIds { get; }

        public IReadOnlyList<string> WordIds { get; }

        public static VoicePattern Parse(string source, IReadOnlyList<VoiceSlotSpec> slots, string paramName)
        {
            if (source == null)
            {
                throw new ArgumentException(paramName + " must not contain null", paramName);
            }

            if (slots == null)
            {
                throw new ArgumentNullException(nameof(slots));
            }

            var parts = new List<VoicePatternPart>();
            var slotIds = new List<string>();
            var wordIds = new List<string>();
            var text = new StringBuilder();
            var i = 0;
            while (i < source.Length)
            {
                var c = source[i];
                if (c == SlotClose || c == WordClose)
                {
                    throw Invalid(source, "has '" + c + "' without its opening bracket", paramName);
                }

                if (c != SlotOpen && c != WordOpen)
                {
                    text.Append(c);
                    i++;
                    continue;
                }

                var close = c == SlotOpen ? SlotClose : WordClose;
                var end = source.IndexOf(close, i + 1);
                if (end < 0)
                {
                    throw Invalid(source, "has '" + c + "' without '" + close + "'", paramName);
                }

                var id = source.Substring(i + 1, end - i - 1).Trim();
                if (id.Length == 0 || id.IndexOfAny(_brackets) >= 0)
                {
                    throw Invalid(source, "has an empty or nested name between '" + c + "' and '" + close + "'", paramName);
                }

                AddText(parts, text);
                if (c == SlotOpen)
                {
                    if (SpecLists.FindById(slots, slot => slot.Id, id) == null)
                    {
                        throw Invalid(source, "names the slot '" + id + "', which the intent does not have", paramName);
                    }

                    if (slotIds.Contains(id))
                    {
                        throw Invalid(source, "names the slot '" + id + "' twice", paramName);
                    }

                    slotIds.Add(id);
                    parts.Add(new VoicePatternPart(VoicePatternPartKind.Slot, id));
                }
                else
                {
                    if (!wordIds.Contains(id))
                    {
                        wordIds.Add(id);
                    }

                    parts.Add(new VoicePatternPart(VoicePatternPartKind.Word, id));
                }

                i = end + 1;
            }

            AddText(parts, text);
            if (parts.Count == 0)
            {
                throw Invalid(source, "has no letter, word or slot", paramName);
            }

            return new VoicePattern(source, parts.AsReadOnly(), slotIds.AsReadOnly(), wordIds.AsReadOnly());
        }

        private static void AddText(List<VoicePatternPart> parts, StringBuilder text)
        {
            var normalized = VoiceText.Normalize(text.ToString());
            text.Clear();
            if (normalized.Length > 0)
            {
                parts.Add(new VoicePatternPart(VoicePatternPartKind.Text, normalized));
            }
        }

        private static ArgumentException Invalid(string source, string problem, string paramName)
        {
            return new ArgumentException(paramName + " '" + source + "' " + problem, paramName);
        }
    }
}

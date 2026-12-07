using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using GameKit.Core;

namespace Brawler.Core
{
    // 引数名を JSON の項目名と同じにするのは、SpecJsonReader が断った引数名からどの項目の誤りかを示すため。
    public sealed class StageSpec
    {
        public const float DefaultLeft = 0f;
        public const float DefaultPlayerX = 1f;
        public const float DefaultPlayerZ = 1.5f;

        private readonly SectionSpec[] _sections;

        public StageSpec(
            string id,
            IReadOnlyList<SectionSpec> sections,
            float left = DefaultLeft,
            float playerX = DefaultPlayerX,
            float playerZ = DefaultPlayerZ,
            string nameKey = null)
        {
            Id = SpecLists.Id(id, nameof(id));
            if (sections == null)
            {
                throw new ArgumentNullException(nameof(sections));
            }

            if (sections.Count == 0)
            {
                throw new ArgumentException("a stage must have at least one section", nameof(sections));
            }

            _sections = SpecLists.UniqueById(sections, s => s.Id, nameof(sections));
            Left = SpecGuard.Finite(left, nameof(left));
            PlayerX = SpecGuard.Finite(playerX, nameof(playerX));
            PlayerZ = SpecGuard.Finite(playerZ, nameof(playerZ));
            NameKey = SpecGuard.NameKey(nameKey);

            var edge = Left;
            for (var i = 0; i < _sections.Length; i++)
            {
                var section = _sections[i];
                if (!(section.Right > edge))
                {
                    throw new ArgumentException(
                        "section '" + section.Id + "' ends at " + Text(section.Right) + ", which is not to the right of where it starts (" + Text(edge) + ")",
                        nameof(sections));
                }

                foreach (var prop in section.Props)
                {
                    // 区画の外の物は、画面が止まっている間に手が届かないので断る。
                    if (prop.X < edge || prop.X > section.Right)
                    {
                        throw new ArgumentException(
                            "section '" + section.Id + "' has a prop at " + Text(prop.X) + ", outside the section (" + Text(edge) + " to " + Text(section.Right) + ")",
                            nameof(sections));
                    }
                }

                // ボスは最後の区画だけに置く。途中で倒すと、先の区画を残したまま勝ちになるため。
                var last = i == _sections.Length - 1;
                if (section.HasBoss != last)
                {
                    throw new ArgumentException(
                        last ? "the last section '" + section.Id + "' has no boss" : "section '" + section.Id + "' has a boss but is not the last section",
                        nameof(sections));
                }

                edge = section.Right;
            }

            if (PlayerX < Left || PlayerX > _sections[0].Right)
            {
                throw new ArgumentOutOfRangeException(nameof(playerX), playerX, nameof(playerX) + " must be within the first section");
            }

            Sections = new ReadOnlyCollection<SectionSpec>(_sections);
        }

        public string Id { get; }

        public IReadOnlyList<SectionSpec> Sections { get; }

        public float Left { get; }

        public float Right => _sections[_sections.Length - 1].Right;

        public float PlayerX { get; }

        public float PlayerZ { get; }

        public string NameKey { get; }

        public float SectionLeft(int index)
        {
            if (index < 0 || index >= _sections.Length)
            {
                throw new ArgumentOutOfRangeException(nameof(index), index, nameof(index) + " must name a section");
            }

            return index == 0 ? Left : _sections[index - 1].Right;
        }

        private static string Text(float value)
        {
            return value.ToString(CultureInfo.InvariantCulture);
        }
    }
}

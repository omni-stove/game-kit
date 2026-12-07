using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using GameKit.Core;

namespace Brawler.Core
{
    // 引数名を JSON の項目名と同じにするのは、SpecJsonReader が断った引数名からどの項目の誤りかを示すため。
    // 左端は持たず、前の区画の右端 (最初の区画ならステージの左端) から始める。区画の間に隙間や重なりを書けないようにするため。
    public sealed class SectionSpec
    {
        public SectionSpec(string id, float right, IReadOnlyList<WaveSpec> waves, IReadOnlyList<PropSpec> props = null)
        {
            Id = SpecLists.Id(id, nameof(id));
            Right = SpecGuard.Finite(right, nameof(right));
            Waves = new ReadOnlyCollection<WaveSpec>(Copy(waves ?? throw new ArgumentNullException(nameof(waves)), nameof(waves)));
            Props = new ReadOnlyCollection<PropSpec>(Copy(props ?? Array.Empty<PropSpec>(), nameof(props)));
        }

        public string Id { get; }

        public float Right { get; }

        public IReadOnlyList<WaveSpec> Waves { get; }

        public IReadOnlyList<PropSpec> Props { get; }

        public bool HasBoss
        {
            get
            {
                foreach (var wave in Waves)
                {
                    foreach (var spawn in wave.Enemies)
                    {
                        if (spawn.Boss)
                        {
                            return true;
                        }
                    }
                }

                return false;
            }
        }

        private static T[] Copy<T>(IReadOnlyList<T> items, string paramName)
            where T : class
        {
            var copy = new T[items.Count];
            for (var i = 0; i < copy.Length; i++)
            {
                copy[i] = items[i] ?? throw new ArgumentException(paramName + " must not contain null", paramName);
            }

            return copy;
        }
    }
}

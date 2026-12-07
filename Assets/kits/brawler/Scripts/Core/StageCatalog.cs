using System;
using System.Collections.Generic;
using GameKit.Core;

namespace Brawler.Core
{
    // 引数名を JSON の項目名と同じにするのは、SpecJsonReader が断った引数名からどの項目の誤りかを示すため。
    // 物を出す区画と同じ所で拾う物の種類も引けるよう、拾う物と残機をステージと一緒に持つ。
    public sealed class StageCatalog
    {
        public const int DefaultLives = 2;

        private readonly IdTable<StageSpec> _stages;
        private readonly IdTable<ItemSpec> _items;

        public StageCatalog(IReadOnlyList<StageSpec> stages, IReadOnlyList<ItemSpec> items, int lives = DefaultLives)
        {
            if (stages == null)
            {
                throw new ArgumentNullException(nameof(stages));
            }

            if (items == null)
            {
                throw new ArgumentNullException(nameof(items));
            }

            // IdTable に空を断らせないのは、その断りの引数名が items になり、JSON の stages でなく items の誤りと示してしまうため。
            if (stages.Count == 0)
            {
                throw new ArgumentException("there must be at least one stage", nameof(stages));
            }

            _stages = new IdTable<StageSpec>(stages, s => s.Id, nameof(stages), true);
            _items = new IdTable<ItemSpec>(items, i => i.Id, nameof(items), true);
            Lives = SpecGuard.NonNegative(lives, nameof(lives));

            foreach (var stage in _stages.Items)
            {
                foreach (var section in stage.Sections)
                {
                    foreach (var prop in section.Props)
                    {
                        if (prop.Drops && Item(prop.Drop) == null)
                        {
                            throw new ArgumentException(
                                "stage '" + stage.Id + "' section '" + section.Id + "' drops '" + prop.Drop + "', which is not among the items", nameof(stages));
                        }
                    }
                }
            }
        }

        public static StageCatalog Default { get; } = new StageCatalog(
            new[]
            {
                new StageSpec(
                    "street",
                    new[]
                    {
                        new SectionSpec(
                            "alley",
                            12f,
                            new[]
                            {
                                new WaveSpec(new[] { new SpawnSpec("grunt", 9f, 1f), new SpawnSpec("grunt", 10f, 2f) }),
                                new WaveSpec(new[] { new SpawnSpec("grunt", 11f, 0.5f), new SpawnSpec("brute", 11.5f, 2.5f) }),
                            },
                            new[] { new PropSpec(6f, 0.5f, drop: "food") }),
                        new SectionSpec(
                            "market",
                            24f,
                            new[]
                            {
                                new WaveSpec(new[] { new SpawnSpec("grunt", 22f, 1f), new SpawnSpec("grunt", 23f, 2f), new SpawnSpec("grunt", 13f, 1.5f) }),
                            },
                            new[] { new PropSpec(18f, 2.5f, drop: "coin") }),
                        new SectionSpec(
                            "yard",
                            36f,
                            new[]
                            {
                                new WaveSpec(new[] { new SpawnSpec("boss", 34f, 1.5f, true), new SpawnSpec("grunt", 35f, 0.5f) }),
                            },
                            new[] { new PropSpec(28f, 1f, drop: "food") }),
                    },
                    nameKey: "brawler.stage.street"),
            },
            new[]
            {
                new ItemSpec("food", heal: 30, nameKey: "brawler.item.food"),
                new ItemSpec("coin", score: 500, nameKey: "brawler.item.coin"),
            });

        public IReadOnlyList<StageSpec> Stages => _stages.Items;

        public IReadOnlyList<ItemSpec> Items => _items.Items;

        public int Lives { get; }

        public StageSpec Find(string id)
        {
            return _stages.TryFind(id, out var stage) ? stage : null;
        }

        public ItemSpec Item(string id)
        {
            return _items.TryFind(id, out var item) ? item : null;
        }
    }
}

using System;
using System.Collections.Generic;

namespace Arena.Core
{
    // 組み替え画面の状態。選んだパーツは Draft にだけ置き、Confirm で能力を出せたときだけ Owned の Loadout にする。
    // 途中の組を Owned に入れないのは、組み替えをやめても保存してある組と試合に出す組が変わらないようにするため。
    public sealed class LoadoutEditor
    {
        public LoadoutEditor(OwnedParts owned, PartCatalog catalog, BodyStats baseline = null)
        {
            Owned = owned ?? throw new ArgumentNullException(nameof(owned));
            Catalog = catalog ?? throw new ArgumentNullException(nameof(catalog));
            Baseline = baseline ?? BodyStats.Default;
            Draft = owned.Loadout;
            SelectedSlot = PartSlots.All[0];
            Stats = TryCompose(Draft);
        }

        public OwnedParts Owned { get; private set; }

        public PartCatalog Catalog { get; }

        public BodyStats Baseline { get; }

        public Loadout Draft { get; private set; }

        public PartSlot SelectedSlot { get; private set; }

        // 最後に決めた組の能力。持っている組が今のパーツの一覧で組めなければ、決めるまで null。
        public RobotStats Stats { get; private set; }

        public bool HasChanges
        {
            get
            {
                foreach (var slot in PartSlots.All)
                {
                    if (!string.Equals(Draft.IdOf(slot), Owned.Loadout.IdOf(slot), StringComparison.Ordinal))
                    {
                        return true;
                    }
                }

                return false;
            }
        }

        public bool CanConfirm => TryCompose(Draft) != null;

        public IReadOnlyList<PartSpec> Choices => Owned.InSlot(SelectedSlot, Catalog);

        public IReadOnlyList<PartSpec> ChoicesIn(PartSlot slot)
        {
            return Owned.InSlot(slot, Catalog);
        }

        public void SelectSlot(PartSlot slot)
        {
            _ = PartSlots.NameOf(slot);
            SelectedSlot = slot;
        }

        // 端で反対の端へ回るのは、スロットが少なく、行き止まりで向きを替えさせるより速く届くため。
        public void MoveSlot(int step)
        {
            var count = PartSlots.All.Count;
            var index = IndexOfSlot(SelectedSlot);
            SelectedSlot = PartSlots.All[Wrap(index + step, count)];
        }

        // 持っていない・一覧に無い・別のスロットのパーツは選ばず false を返す。
        public bool CanChoose(string id)
        {
            return Owned.Owns(id) && Catalog.TryFind(id, out var part) && part.Slot == SelectedSlot;
        }

        public bool Choose(string id)
        {
            if (!CanChoose(id))
            {
                return false;
            }

            Draft = Draft.With(SelectedSlot, id);
            return true;
        }

        // 選んだスロットの持っているパーツを一覧の順に回す。替わらなかったら (持っているのが 1 つ以下なら) false。
        public bool Cycle(int step)
        {
            var choices = Choices;
            if (choices.Count == 0)
            {
                return false;
            }

            var current = Draft.IdOf(SelectedSlot);
            var index = -1;
            for (var i = 0; i < choices.Count; i++)
            {
                if (string.Equals(choices[i].Id, current, StringComparison.Ordinal))
                {
                    index = i;
                    break;
                }
            }

            var next = index < 0 ? (step >= 0 ? 0 : choices.Count - 1) : Wrap(index + step, choices.Count);
            var id = choices[next].Id;
            if (string.Equals(id, current, StringComparison.Ordinal))
            {
                return false;
            }

            Draft = Draft.With(SelectedSlot, id);
            return true;
        }

        // 組めない Draft は LoadoutException で断り、Owned と Stats を変えない。
        public RobotStats Confirm()
        {
            var stats = RobotStatsComposer.Compose(Draft, Catalog, Baseline);
            Owned = Owned.WithLoadout(Draft);
            Stats = stats;
            return stats;
        }

        public void Revert()
        {
            Draft = Owned.Loadout;
        }

        // 手に入れたパーツを足す。Draft と決めた組は変えない。
        // 一覧に無い id を足すと、書いたセーブが読み直せなくなるので断る。
        public void Acquire(string id)
        {
            if (!Catalog.TryFind(id, out _))
            {
                throw new ArgumentException("is not in the part catalog", nameof(id));
            }

            Owned = Owned.WithPart(id);
        }

        private RobotStats TryCompose(Loadout loadout)
        {
            try
            {
                return RobotStatsComposer.Compose(loadout, Catalog, Baseline);
            }
            catch (LoadoutException)
            {
                return null;
            }
        }

        private static int IndexOfSlot(PartSlot slot)
        {
            for (var i = 0; i < PartSlots.All.Count; i++)
            {
                if (PartSlots.All[i] == slot)
                {
                    return i;
                }
            }

            throw new ArgumentOutOfRangeException(nameof(slot), slot, "is not a defined PartSlot");
        }

        private static int Wrap(int index, int count)
        {
            var wrapped = index % count;
            return wrapped < 0 ? wrapped + count : wrapped;
        }
    }
}

using System;
using System.Globalization;

namespace GameKit.Net
{
    // 落ちてもよい届け方で送れるよう、差分は受け手が受け取ったと知らせてきたスナップショットを基準に取る。
    // 毎 tick 届くので GC を起こさないよう、基準を解くときも作り直さず、受け取った入れ物の中身を基準で埋める。
    // 中身の表はゲームごとに違うので、tick と基準の tick だけをここで書き、表は派生の型が書く。
    public abstract class DeltaSnapshot<TSnapshot>
        where TSnapshot : DeltaSnapshot<TSnapshot>
    {
        public const int NoBaseline = -1;

        public int Tick { get; set; }

        public TSnapshot Baseline { get; set; }

        public int BaselineTick { get; private set; } = NoBaseline;

        public bool IsComplete { get; private set; } = true;

        public void Clear()
        {
            Tick = 0;
            Baseline = null;
            BaselineTick = NoBaseline;
            IsComplete = true;
            ClearParts();
        }

        // Baseline は写さない。取っておく側が古い基準をつかんだままにしないため。
        public void CopyFrom(TSnapshot other)
        {
            if (other == null)
            {
                throw new ArgumentNullException(nameof(other));
            }

            Tick = other.Tick;
            Baseline = null;
            BaselineTick = other.BaselineTick;
            IsComplete = other.IsComplete;
            CopyPartsFrom(other);
        }

        public bool TryResolve(TSnapshot baseline)
        {
            if (IsComplete)
            {
                return true;
            }

            if (baseline == null || ReferenceEquals(baseline, this) || !baseline.IsComplete || baseline.Tick != BaselineTick)
            {
                return false;
            }

            if (!CanFillPartsFrom(baseline))
            {
                return false;
            }

            FillPartsFrom(baseline);
            IsComplete = true;
            return true;
        }

        public void Write(MessageWriter writer)
        {
            if (writer == null)
            {
                throw new ArgumentNullException(nameof(writer));
            }

            var baseline = Baseline;
            if (Tick < 0)
            {
                throw new InvalidOperationException("snapshot tick must not be negative");
            }

            if (baseline != null && (ReferenceEquals(baseline, this) || baseline.Tick >= Tick))
            {
                throw new InvalidOperationException(
                    "the baseline of snapshot " + Text(Tick) + " must be an older snapshot (got tick " + Text(baseline.Tick) + ")");
            }

            writer.WriteInt32(Tick);
            writer.WriteInt32(baseline != null ? baseline.Tick : NoBaseline);
            WriteParts(writer, baseline);
        }

        public void Read(MessageReader reader)
        {
            if (reader == null)
            {
                throw new ArgumentNullException(nameof(reader));
            }

            Baseline = null;
            Tick = reader.ReadInt32AtLeast(0, "snapshot tick");
            BaselineTick = reader.ReadInt32AtLeast(NoBaseline, "baseline tick");
            if (BaselineTick >= Tick)
            {
                throw new MessageReadException(
                    "snapshot " + Text(Tick) + " is a diff against a newer snapshot " + Text(BaselineTick));
            }

            // 中身を読み損ねたときに、前に読んだ揃った中身と取り違えないよう、読み終えるまでは揃っていないことにする。
            IsComplete = false;
            IsComplete = ReadParts(reader, BaselineTick != NoBaseline);
        }

        protected abstract void ClearParts();

        protected abstract void CopyPartsFrom(TSnapshot other);

        // 先に全部を確かめてから埋めるのは、埋めかけで断ると、受け取った中身が基準と混ざったまま残るため。
        protected abstract bool CanFillPartsFrom(TSnapshot baseline);

        protected abstract void FillPartsFrom(TSnapshot baseline);

        protected abstract void WriteParts(MessageWriter writer, TSnapshot baseline);

        protected abstract bool ReadParts(MessageReader reader, bool hasBaseline);

        private static string Text(int value)
        {
            return value.ToString(CultureInfo.InvariantCulture);
        }
    }
}

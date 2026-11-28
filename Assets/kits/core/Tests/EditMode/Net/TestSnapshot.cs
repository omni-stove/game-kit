namespace GameKit.Net.Tests
{
    // ゲームのスナップショットの代わり。並びの外に、変わったときだけ載る値 (Score) を 1 つ持つ。
    internal sealed class TestSnapshot : DeltaSnapshot<TestSnapshot>
    {
        public const int MaxRows = 4;

        private bool _hasScore = true;

        public TestSnapshot()
        {
            Rows = new SnapshotList<TestRow>(MaxRows, "row");
        }

        public int Score { get; set; }

        public SnapshotList<TestRow> Rows { get; }

        public bool HasScore => _hasScore;

        protected override void ClearParts()
        {
            Score = 0;
            _hasScore = true;
            Rows.Clear();
        }

        protected override void CopyPartsFrom(TestSnapshot other)
        {
            Score = other.Score;
            _hasScore = other._hasScore;
            Rows.CopyFrom(other.Rows);
        }

        protected override bool CanFillPartsFrom(TestSnapshot baseline)
        {
            return Rows.CanFillFrom(baseline.Rows);
        }

        protected override void FillPartsFrom(TestSnapshot baseline)
        {
            if (!_hasScore)
            {
                Score = baseline.Score;
                _hasScore = true;
            }

            Rows.FillFrom(baseline.Rows);
        }

        protected override void WriteParts(MessageWriter writer, TestSnapshot baseline)
        {
            var scoreChanged = baseline == null || Score != baseline.Score;
            writer.WriteBool(scoreChanged);
            if (scoreChanged)
            {
                writer.WriteInt32(Score);
            }

            Rows.Write(writer, baseline?.Rows);
        }

        protected override bool ReadParts(MessageReader reader, bool hasBaseline)
        {
            _hasScore = reader.ReadBool();
            if (!hasBaseline && !_hasScore)
            {
                throw new MessageReadException("a test snapshot without a baseline must carry its score");
            }

            if (_hasScore)
            {
                Score = reader.ReadInt32();
            }

            Rows.Read(reader, hasBaseline);
            return _hasScore && Rows.IsComplete;
        }
    }
}

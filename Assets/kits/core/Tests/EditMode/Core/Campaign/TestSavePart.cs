using System;
using System.Collections.Generic;

namespace GameKit.Core.Tests
{
    // core のテストはジャンルの部品を引けないので、持ち物の名前を並べるだけの部品で CampaignSave の読み書きを確かめる。
    public sealed class TestSavePart : ICampaignSavePart
    {
        public const string ItemsKey = "items";

        private static readonly string[] _keys = { ItemsKey };

        private readonly Action<CampaignSaveWriter> _write;

        public TestSavePart(IEnumerable<string> items, int readVersion = CampaignSave.CurrentVersion, Action<CampaignSaveWriter> write = null)
        {
            if (items == null)
            {
                throw new ArgumentNullException(nameof(items));
            }

            var list = new List<string>();
            foreach (var item in items)
            {
                if (string.IsNullOrEmpty(item))
                {
                    throw new ArgumentException("items must not contain an empty name", nameof(items));
                }

                list.Add(item);
            }

            Items = list.AsReadOnly();
            ReadVersion = readVersion;
            _write = write;
        }

        public static ICampaignSavePartFormat<TestSavePart> Format { get; } = new TestSavePartFormat(_keys);

        public IReadOnlyList<string> Items { get; }

        public int ReadVersion { get; }

        public static TestSavePart Of(params string[] items)
        {
            return new TestSavePart(items);
        }

        public void Write(CampaignSaveWriter writer)
        {
            if (writer == null)
            {
                throw new ArgumentNullException(nameof(writer));
            }

            if (_write != null)
            {
                _write(writer);
                return;
            }

            writer.BeginArray(ItemsKey);
            foreach (var item in Items)
            {
                writer.StringElement(item);
            }

            writer.EndArray();
        }
    }

    public sealed class TestSavePartFormat : ICampaignSavePartFormat<TestSavePart>
    {
        private readonly Func<IReadOnlyDictionary<string, object>, int, TestSavePart> _read;

        public TestSavePartFormat(IReadOnlyList<string> keys, Func<IReadOnlyDictionary<string, object>, int, TestSavePart> read = null)
        {
            Keys = keys;
            _read = read;
        }

        public IReadOnlyList<string> Keys { get; }

        public TestSavePart Read(IReadOnlyDictionary<string, object> root, int version)
        {
            return _read != null ? _read(root, version) : new TestSavePart(CampaignSaveFields.ReadStrings(root, TestSavePart.ItemsKey), version);
        }
    }
}

using System.Collections.Generic;

namespace GameKit.Core.Tests
{
    // 名簿を運ぶメッセージの代わり。ゲームのメッセージと違って中身を確かめないので、VoiceRoster が自分で断るかを試せる。
    internal sealed class TestVoiceRoster : IVoiceRosterSource
    {
        private readonly List<(int PlayerId, string ProductUserId, bool Verified)> _entries = new List<(int, string, bool)>();

        public int Count => _entries.Count;

        public static TestVoiceRoster Of(params (int PlayerId, string ProductUserId)[] entries)
        {
            var roster = new TestVoiceRoster();
            foreach (var entry in entries)
            {
                roster.Add(entry.PlayerId, entry.ProductUserId, true);
            }

            return roster;
        }

        public TestVoiceRoster Add(int playerId, string productUserId, bool verified)
        {
            _entries.Add((playerId, productUserId, verified));
            return this;
        }

        public int PlayerId(int index)
        {
            return _entries[index].PlayerId;
        }

        public string ProductUserId(int index)
        {
            return _entries[index].ProductUserId;
        }

        public bool Verified(int index)
        {
            return _entries[index].Verified;
        }
    }
}

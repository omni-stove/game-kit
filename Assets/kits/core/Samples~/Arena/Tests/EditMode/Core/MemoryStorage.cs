using System;
using System.Collections.Generic;
using GameKit.Core;

namespace GameKit.Samples.Arena.Core.Tests
{
    // テストがディスクのセーブに触れないよう、セーブスロットをメモリに置く。
    internal sealed class MemoryStorage : ISaveStorage
    {
        public Dictionary<string, string> Files { get; } = new Dictionary<string, string>(StringComparer.Ordinal);

        public bool TryRead(string slot, out string text)
        {
            return Files.TryGetValue(slot, out text);
        }

        public void Write(string slot, string text)
        {
            Files[slot] = text;
        }

        public void Delete(string slot)
        {
            Files.Remove(slot);
        }
    }
}

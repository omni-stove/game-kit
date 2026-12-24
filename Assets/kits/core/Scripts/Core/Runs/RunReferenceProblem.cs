using System;
using System.Collections.Generic;
using System.Globalization;

namespace GameKit.Core
{
    // 参照の誤りを、投げずに一覧の何番目のどの項目かで返す。Spec のコンストラクターは引数名で、RunJson は JSON の項目のパスで断るので、検査を 1 つにしてそれぞれが包む。
    internal sealed class RunReferenceProblem
    {
        private RunReferenceProblem(int index, string item, string message)
        {
            Index = index;
            Item = item;
            Message = message;
        }

        public int Index { get; }

        public string Item { get; }

        public string Message { get; }

        public ArgumentException ToException(string listName)
        {
            return ToException(listName, listName);
        }

        public ArgumentException ToException(string listName, string paramName)
        {
            return new ArgumentException(PathIn(listName) + ": " + Message, paramName);
        }

        public string PathIn(string listPath)
        {
            return listPath + "[" + Index.ToString(CultureInfo.InvariantCulture) + "]." + Item;
        }

        public static RunReferenceProblem FindUnknown<T>(
            IReadOnlyList<T> items, Func<T, string> idOf, Func<T, string> referenceOf, HashSet<string> known, string item, string what)
        {
            for (var i = 0; i < items.Count; i++)
            {
                var reference = referenceOf(items[i]);
                if (reference.Length > 0 && !known.Contains(reference))
                {
                    return new RunReferenceProblem(i, item, "'" + idOf(items[i]) + "' names the unknown " + what + " '" + reference + "'");
                }
            }

            return null;
        }

        // 前提が輪になると輪の中のどれも出せなくなるので、無い Id と合わせて読み込みで止める。
        public static RunReferenceProblem FindPrerequisite<T>(IReadOnlyList<T> items, Func<T, string> idOf, Func<T, IReadOnlyList<string>> requiresOf, string item, string what)
        {
            var indexOf = new Dictionary<string, int>(StringComparer.Ordinal);
            for (var i = 0; i < items.Count; i++)
            {
                indexOf[idOf(items[i])] = i;
            }

            for (var i = 0; i < items.Count; i++)
            {
                foreach (var required in requiresOf(items[i]))
                {
                    if (!indexOf.ContainsKey(required))
                    {
                        return new RunReferenceProblem(i, item, "'" + idOf(items[i]) + "' needs the unknown " + what + " '" + required + "'");
                    }
                }
            }

            // 0 は未訪問、1 は辿っている途中、2 は輪が無いと分かったもの。
            var state = new int[items.Count];
            var trail = new List<int>();
            for (var i = 0; i < items.Count; i++)
            {
                var cycle = Visit(i, items, idOf, requiresOf, indexOf, state, trail);
                if (cycle != null)
                {
                    return new RunReferenceProblem(cycle[0], item, what + " '" + idOf(items[cycle[0]]) + "' needs itself: " + Describe(cycle, items, idOf));
                }
            }

            return null;
        }

        private static List<int> Visit<T>(
            int index,
            IReadOnlyList<T> items,
            Func<T, string> idOf,
            Func<T, IReadOnlyList<string>> requiresOf,
            Dictionary<string, int> indexOf,
            int[] state,
            List<int> trail)
        {
            if (state[index] == 2)
            {
                return null;
            }

            if (state[index] == 1)
            {
                var start = trail.IndexOf(index);
                var cycle = trail.GetRange(start, trail.Count - start);
                cycle.Add(index);
                return cycle;
            }

            state[index] = 1;
            trail.Add(index);
            foreach (var required in requiresOf(items[index]))
            {
                var cycle = Visit(indexOf[required], items, idOf, requiresOf, indexOf, state, trail);
                if (cycle != null)
                {
                    return cycle;
                }
            }

            trail.RemoveAt(trail.Count - 1);
            state[index] = 2;
            return null;
        }

        private static string Describe<T>(List<int> cycle, IReadOnlyList<T> items, Func<T, string> idOf)
        {
            var ids = new string[cycle.Count];
            for (var i = 0; i < ids.Length; i++)
            {
                ids[i] = idOf(items[cycle[i]]);
            }

            return string.Join(" -> ", ids);
        }
    }
}

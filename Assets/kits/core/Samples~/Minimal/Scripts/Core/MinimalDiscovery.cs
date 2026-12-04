using System;
using System.Collections.Generic;
using System.Numerics;
using GameKit.Core;

namespace GameKit.Samples.Minimal
{
    // 図鑑・探索済み・見つけた移動先は、遊び直しても残す。回ごとに作り直す MinimalGame の外に置くのはそのため。
    // 保存はクラウドへ送らない手元だけの枠に書く。同意の前でも遊んだ分を失わないため。
    public sealed class MinimalDiscovery
    {
        public const string CodexSlot = "minimal-codex";
        public const string MapRevealSlot = "minimal-map-reveal";
        public const string FastTravelSlot = "minimal-fast-travel";

        // 飛べない理由の Id。表示の文は MinimalTextKeys が引く。
        public const string RoundBlocker = "round";
        public const string CraftingBlocker = "crafting";

        private readonly ISaveStorage _storage;
        private readonly Action<string> _warn;
        private readonly List<CodexDiscovery> _raised = new List<CodexDiscovery>();
        private readonly List<string> _blockers = new List<string>();
        private string _destinationId;

        public MinimalDiscovery(CodexSpec codex, MapRevealSpec mapReveal, FastTravelSpec fastTravel, ISaveStorage storage, Action<string> warn = null)
        {
            Codex = new CodexTracker(codex ?? throw new ArgumentNullException(nameof(codex)));
            Map = new MapReveal(mapReveal ?? throw new ArgumentNullException(nameof(mapReveal)));
            Travel = new FastTravelPoints(fastTravel ?? throw new ArgumentNullException(nameof(fastTravel)));
            _storage = storage ?? throw new ArgumentNullException(nameof(storage));
            _warn = warn;
        }

        public CodexTracker Codex { get; }

        public CodexRecord Record { get; private set; } = CodexRecord.Empty;

        public MapReveal Map { get; }

        public FastTravelPoints Travel { get; }

        public int CodexTotal => Codex.Spec.Entries.Count;

        public int CodexCompleted
        {
            get
            {
                var completed = 0;
                foreach (var progress in Codex.Progress(Record))
                {
                    completed += progress.Completed;
                }

                return completed;
            }
        }

        // 項目の無い図鑑は 0 にし、CodexProgress と同じく空を埋まった扱いにしない。
        public float CodexFraction => CodexTotal == 0 ? 0f : (float)CodexCompleted / CodexTotal;

        public float ExploredFraction => Map.RevealedFraction;

        // 選んだ移動先がまだ見つかっていなければ、見つけた中で表の最初のものにする。
        public FastTravelPoint Destination
        {
            get
            {
                var discovered = Travel.Discovered;
                if (discovered.Count == 0)
                {
                    return null;
                }

                foreach (var point in discovered)
                {
                    if (string.Equals(point.Id, _destinationId, StringComparison.Ordinal))
                    {
                        return point;
                    }
                }

                return discovered[0];
            }
        }

        public static void BlockersOf(MinimalGame game, List<string> blockers)
        {
            if (game == null)
            {
                throw new ArgumentNullException(nameof(game));
            }

            if (blockers == null)
            {
                throw new ArgumentNullException(nameof(blockers));
            }

            blockers.Clear();
            if (game.State != GameModeState.Playing)
            {
                blockers.Add(RoundBlocker);
            }

            if (game.Crafting.IsCrafting)
            {
                blockers.Add(CraftingBlocker);
            }
        }

        // 壊れた保存で遊べなくならないよう、読めない枠は警告して空から始める。次に保存したときに上書きする。
        public void Load()
        {
            Record = CodexRecord.Empty;
            if (_storage.TryRead(CodexSlot, out var codex) && codex != null)
            {
                try
                {
                    Record = CodexRecord.FromJson(codex);
                }
                catch (FormatException e)
                {
                    Warn(CodexSlot, e.Message);
                }
            }

            Map.Clear();
            if (_storage.TryRead(MapRevealSlot, out var map) && map != null && !Map.TryRestore(map, out var mapProblem))
            {
                Warn(MapRevealSlot, mapProblem);
            }

            if (_storage.TryRead(FastTravelSlot, out var travel) && travel != null && !Travel.TryRestore(travel, out var travelProblem))
            {
                Warn(FastTravelSlot, travelProblem);
            }
        }

        public void Save()
        {
            _storage.Write(CodexSlot, Record.ToJson());
            _storage.Write(MapRevealSlot, Map.ToBase64());
            _storage.Write(FastTravelSlot, Travel.ToJson());
        }

        // 当てた的は図鑑の最初の段階で、壊した的は最後の段階で記録する。段階の名前を data に任せ、コードに書かないため。
        public IReadOnlyList<CodexDiscovery> SeeTarget(MinimalTarget target)
        {
            return RecordTarget(target, Codex.Spec.Stages[0]);
        }

        public IReadOnlyList<CodexDiscovery> BreakTarget(MinimalTarget target)
        {
            return RecordTarget(target, Codex.Spec.Stages[Codex.Spec.Stages.Count - 1]);
        }

        public int Walk(Vector3 feet, List<FastTravelPoint> found)
        {
            if (found == null)
            {
                throw new ArgumentNullException(nameof(found));
            }

            found.Clear();
            var revealed = Map.Reveal(feet);
            found.AddRange(Travel.DiscoverNear(feet));
            return revealed;
        }

        public FastTravelPoint SelectNextDestination()
        {
            var discovered = Travel.Discovered;
            if (discovered.Count == 0)
            {
                _destinationId = null;
                return null;
            }

            var current = Destination;
            var index = 0;
            for (var i = 0; i < discovered.Count; i++)
            {
                if (ReferenceEquals(discovered[i], current))
                {
                    index = (i + 1) % discovered.Count;
                    break;
                }
            }

            _destinationId = discovered[index].Id;
            return discovered[index];
        }

        // 着いた周りを探索済みにするのは呼ぶ側が Walk で行い、開いたマスを他の歩きと同じく知らせられるようにする。
        public FastTravelRefusal TravelTo(MinimalGame game, out FastTravelPoint destination, out string blockerId)
        {
            if (game == null)
            {
                throw new ArgumentNullException(nameof(game));
            }

            BlockersOf(game, _blockers);
            var refusal = Travel.Check(Destination?.Id, _blockers, out destination, out blockerId);
            if (refusal != FastTravelRefusal.None)
            {
                return refusal;
            }

            game.Teleport(destination.Position, destination.HeadingDegrees);
            return FastTravelRefusal.None;
        }

        private IReadOnlyList<CodexDiscovery> RecordTarget(MinimalTarget target, string stage)
        {
            if (target == null)
            {
                throw new ArgumentNullException(nameof(target));
            }

            _raised.Clear();
            Record = Codex.Record(Record, target.CodexId, stage, _raised);
            return _raised.ToArray();
        }

        private void Warn(string slot, string problem)
        {
            _warn?.Invoke("save slot '" + slot + "' could not be read; starting from nothing: " + problem);
        }
    }
}

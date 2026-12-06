using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace Shmup.Core
{
    public sealed class PatternCatalog
    {
        public const string RingId = "ring";
        public const string AimedId = "aimed";
        public const string FanId = "fan";
        public const string SpiralId = "spiral";
        public const string OpeningId = "opening";

        private readonly Dictionary<string, Pattern> _byId = new Dictionary<string, Pattern>(StringComparer.Ordinal);

        public PatternCatalog(IEnumerable<Pattern> patterns)
        {
            if (patterns == null)
            {
                throw new ArgumentNullException(nameof(patterns));
            }

            var list = new List<Pattern>();
            foreach (var pattern in patterns)
            {
                if (pattern == null)
                {
                    throw new ArgumentException("patterns must not contain null", nameof(patterns));
                }

                if (!_byId.TryAdd(pattern.Id, pattern))
                {
                    throw new ArgumentException("pattern id '" + pattern.Id + "' is used by more than one pattern", nameof(patterns));
                }

                list.Add(pattern);
            }

            Patterns = new ReadOnlyCollection<Pattern>(list);

            // 再生の途中で引けない Id や、自分を含み続けて終わらない合成に出会わないよう、作る時点で断る。
            var done = new HashSet<string>(StringComparer.Ordinal);
            foreach (var pattern in list)
            {
                var problem = StepProblem(pattern, new List<string>(), done);
                if (problem != null)
                {
                    throw new ArgumentException(problem, nameof(patterns));
                }
            }
        }

        // patterns.json が見つからないか読めないときに使う。同梱の patterns.json と同じ中身にし、JSON を消しても敵の撃つ弾幕が変わらないようにする。
        public static PatternCatalog Default { get; } = new PatternCatalog(new[]
        {
            new Pattern(RingId, PatternKind.Ring, count: 8, angle: 0f, speed: 120f, radius: 4f, visualId: "bullet.round"),
            new Pattern(AimedId, PatternKind.Aimed, count: 1, speed: 180f, radius: 3f, interval: 0.25f, repeat: 3, visualId: "bullet.needle"),
            new Pattern(FanId, PatternKind.Fan, count: 5, angle: 270f, spread: 60f, speed: 140f, radius: 4f, visualId: "bullet.round"),
            new Pattern(
                SpiralId, PatternKind.Spiral, count: 4, angle: 0f, spin: 10f, speed: 100f, acceleration: 20f, radius: 4f, interval: 0.05f, repeat: 36,
                visualId: "bullet.small"),
            new Pattern(
                OpeningId,
                PatternKind.Sequence,
                steps: new[] { new PatternStep(RingId, 0f), new PatternStep(AimedId, 0.5f), new PatternStep(FanId, 1f) }),
        });

        public IReadOnlyList<Pattern> Patterns { get; }

        public bool Contains(string id)
        {
            return id != null && _byId.ContainsKey(id);
        }

        public Pattern Find(string id)
        {
            if (id == null)
            {
                throw new ArgumentNullException(nameof(id));
            }

            if (!_byId.TryGetValue(id, out var pattern))
            {
                throw new ArgumentOutOfRangeException(nameof(id), id, "no pattern with this id");
            }

            return pattern;
        }

        private string StepProblem(Pattern pattern, List<string> path, HashSet<string> done)
        {
            if (done.Contains(pattern.Id))
            {
                return null;
            }

            if (path.Contains(pattern.Id))
            {
                path.Add(pattern.Id);
                return "pattern '" + pattern.Id + "' contains itself: " + string.Join(" > ", path);
            }

            path.Add(pattern.Id);
            foreach (var step in pattern.Steps)
            {
                if (!_byId.TryGetValue(step.PatternId, out var child))
                {
                    return "pattern '" + pattern.Id + "' has a step with unknown patternId '" + step.PatternId + "'";
                }

                var problem = StepProblem(child, path, done);
                if (problem != null)
                {
                    return problem;
                }
            }

            path.RemoveAt(path.Count - 1);
            done.Add(pattern.Id);
            return null;
        }
    }
}

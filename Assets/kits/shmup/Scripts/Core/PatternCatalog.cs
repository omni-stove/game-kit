using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace Shmup.Core
{
    public sealed class PatternCatalog
    {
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

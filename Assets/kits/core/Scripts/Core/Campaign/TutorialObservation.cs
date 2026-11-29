using System;
using System.Collections.Generic;

namespace GameKit.Core
{
    public readonly struct TutorialObservation
    {
        private readonly string[] _actions;

        public TutorialObservation(float deltaSeconds, float movedMeters, int hits, IEnumerable<string> actions = null)
        {
            if (!(deltaSeconds >= 0f) || float.IsInfinity(deltaSeconds))
            {
                throw new ArgumentOutOfRangeException(nameof(deltaSeconds), deltaSeconds, "deltaSeconds must be a non-negative finite number");
            }

            if (!(movedMeters >= 0f) || float.IsInfinity(movedMeters))
            {
                throw new ArgumentOutOfRangeException(nameof(movedMeters), movedMeters, "movedMeters must be a non-negative finite number");
            }

            if (hits < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(hits), hits, "hits must not be negative");
            }

            DeltaSeconds = deltaSeconds;
            MovedMeters = movedMeters;
            Hits = hits;
            _actions = Collect(actions);
        }

        public float DeltaSeconds { get; }

        public float MovedMeters { get; }

        public int Hits { get; }

        public IReadOnlyList<string> Actions => _actions ?? Array.Empty<string>();

        // 大文字と小文字は区別する。ジャンルが決めた Id とずれたら、黙って一致させずに手順が進まないことで気づけるようにするため。
        public bool Saw(string actionId)
        {
            if (string.IsNullOrWhiteSpace(actionId))
            {
                throw new ArgumentException("actionId must not be empty", nameof(actionId));
            }

            return _actions != null && Array.IndexOf(_actions, actionId) >= 0;
        }

        private static string[] Collect(IEnumerable<string> actions)
        {
            if (actions == null)
            {
                return Array.Empty<string>();
            }

            List<string> collected = null;
            foreach (var action in actions)
            {
                if (string.IsNullOrWhiteSpace(action))
                {
                    throw new ArgumentException("action ids must not be empty", nameof(actions));
                }

                collected = collected ?? new List<string>(4);
                if (!collected.Contains(action))
                {
                    collected.Add(action);
                }
            }

            return collected == null ? Array.Empty<string>() : collected.ToArray();
        }
    }
}

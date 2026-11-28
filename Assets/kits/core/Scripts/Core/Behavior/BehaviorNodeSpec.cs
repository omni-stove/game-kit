using System;
using System.Collections.Generic;

namespace GameKit.Core
{
    public sealed class BehaviorNodeSpec
    {
        private static readonly IReadOnlyList<BehaviorNodeSpec> _noChildren = Array.AsReadOnly(Array.Empty<BehaviorNodeSpec>());

        private BehaviorNodeSpec(
            BehaviorNodeKind kind,
            IReadOnlyList<BehaviorNodeSpec> children,
            string key,
            BehaviorArgs args,
            float seconds,
            float randomSeconds,
            int count,
            BehaviorParallelPolicy succeedOn,
            BehaviorParallelPolicy failOn)
        {
            Kind = kind;
            Children = children;
            Key = key;
            Args = args;
            Seconds = seconds;
            RandomSeconds = randomSeconds;
            Count = count;
            SucceedOn = succeedOn;
            FailOn = failOn;
        }

        public BehaviorNodeKind Kind { get; }

        public IReadOnlyList<BehaviorNodeSpec> Children { get; }

        public string Key { get; }

        public BehaviorArgs Args { get; }

        public float Seconds { get; }

        public float RandomSeconds { get; }

        public int Count { get; }

        public bool RepeatsForever => Kind == BehaviorNodeKind.Repeat && Count == 0;

        public BehaviorParallelPolicy SucceedOn { get; }

        public BehaviorParallelPolicy FailOn { get; }

        public static BehaviorNodeSpec Sequence(IReadOnlyList<BehaviorNodeSpec> children)
        {
            return Composite(BehaviorNodeKind.Sequence, children, BehaviorParallelPolicy.All, BehaviorParallelPolicy.One);
        }

        public static BehaviorNodeSpec Selector(IReadOnlyList<BehaviorNodeSpec> children)
        {
            return Composite(BehaviorNodeKind.Selector, children, BehaviorParallelPolicy.All, BehaviorParallelPolicy.One);
        }

        public static BehaviorNodeSpec Parallel(IReadOnlyList<BehaviorNodeSpec> children)
        {
            return Parallel(children, BehaviorParallelPolicy.All, BehaviorParallelPolicy.One);
        }

        public static BehaviorNodeSpec Parallel(IReadOnlyList<BehaviorNodeSpec> children, BehaviorParallelPolicy succeedOn, BehaviorParallelPolicy failOn)
        {
            SpecGuard.Defined(succeedOn, nameof(succeedOn));
            SpecGuard.Defined(failOn, nameof(failOn));
            return Composite(BehaviorNodeKind.Parallel, children, succeedOn, failOn);
        }

        public static BehaviorNodeSpec Condition(string key)
        {
            return Condition(key, BehaviorArgs.Empty);
        }

        public static BehaviorNodeSpec Condition(string key, BehaviorArgs args)
        {
            return Leaf(BehaviorNodeKind.Condition, key, args);
        }

        public static BehaviorNodeSpec Action(string key)
        {
            return Action(key, BehaviorArgs.Empty);
        }

        public static BehaviorNodeSpec Action(string key, BehaviorArgs args)
        {
            return Leaf(BehaviorNodeKind.Action, key, args);
        }

        public static BehaviorNodeSpec Wait(float seconds)
        {
            return Wait(seconds, 0f);
        }

        public static BehaviorNodeSpec Wait(float seconds, float randomSeconds)
        {
            SpecGuard.NonNegativeFinite(seconds, nameof(seconds));
            SpecGuard.NonNegativeFinite(randomSeconds, nameof(randomSeconds));
            return new BehaviorNodeSpec(
                BehaviorNodeKind.Wait, _noChildren, string.Empty, BehaviorArgs.Empty, seconds, randomSeconds, 0, BehaviorParallelPolicy.All, BehaviorParallelPolicy.One);
        }

        public static BehaviorNodeSpec RepeatForever(BehaviorNodeSpec child)
        {
            return Decorator(BehaviorNodeKind.Repeat, child, 0);
        }

        public static BehaviorNodeSpec Repeat(BehaviorNodeSpec child, int count)
        {
            SpecGuard.AtLeast(count, 1, nameof(count));
            return Decorator(BehaviorNodeKind.Repeat, child, count);
        }

        public static BehaviorNodeSpec Invert(BehaviorNodeSpec child)
        {
            return Decorator(BehaviorNodeKind.Invert, child, 0);
        }

        private static BehaviorNodeSpec Composite(
            BehaviorNodeKind kind, IReadOnlyList<BehaviorNodeSpec> children, BehaviorParallelPolicy succeedOn, BehaviorParallelPolicy failOn)
        {
            if (children == null)
            {
                throw new ArgumentNullException(nameof(children));
            }

            if (children.Count == 0)
            {
                throw new ArgumentException("children must have at least one node", nameof(children));
            }

            var copy = new BehaviorNodeSpec[children.Count];
            for (var i = 0; i < copy.Length; i++)
            {
                copy[i] = children[i] ?? throw new ArgumentException("children must not contain null", nameof(children));
            }

            return new BehaviorNodeSpec(kind, Array.AsReadOnly(copy), string.Empty, BehaviorArgs.Empty, 0f, 0f, 0, succeedOn, failOn);
        }

        private static BehaviorNodeSpec Leaf(BehaviorNodeKind kind, string key, BehaviorArgs args)
        {
            if (key == null)
            {
                throw new ArgumentNullException(nameof(key));
            }

            if (key.Trim().Length == 0)
            {
                throw new ArgumentException("key must not be blank", nameof(key));
            }

            if (args == null)
            {
                throw new ArgumentNullException(nameof(args));
            }

            return new BehaviorNodeSpec(kind, _noChildren, key.Trim(), args, 0f, 0f, 0, BehaviorParallelPolicy.All, BehaviorParallelPolicy.One);
        }

        private static BehaviorNodeSpec Decorator(BehaviorNodeKind kind, BehaviorNodeSpec child, int count)
        {
            if (child == null)
            {
                throw new ArgumentNullException(nameof(child));
            }

            return new BehaviorNodeSpec(kind, Array.AsReadOnly(new[] { child }), string.Empty, BehaviorArgs.Empty, 0f, 0f, count, BehaviorParallelPolicy.All, BehaviorParallelPolicy.One);
        }
    }
}

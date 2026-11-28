using System;
using System.Collections.Generic;

namespace GameKit.Core
{
    public sealed class BehaviorTree
    {
        private readonly Node _root;
        private double _pendingTicks;

        public BehaviorTree(BehaviorTreeSpec spec, BehaviorHandlers handlers, int seed)
            : this(spec, handlers, new Blackboard(), seed)
        {
        }

        public BehaviorTree(BehaviorTreeSpec spec, BehaviorHandlers handlers, Blackboard blackboard, int seed)
        {
            Spec = spec ?? throw new ArgumentNullException(nameof(spec));
            if (handlers == null)
            {
                throw new ArgumentNullException(nameof(handlers));
            }

            if (blackboard == null)
            {
                throw new ArgumentNullException(nameof(blackboard));
            }

            // 登録し忘れた扱い手は、その節に初めて来たときではなく作るときに全部挙げて断る。来ない枝に潜んだ書き忘れも見つけるため。
            var missing = new List<string>();
            foreach (var key in spec.ConditionKeys)
            {
                if (!handlers.HasCondition(key))
                {
                    missing.Add("condition '" + key + "'");
                }
            }

            foreach (var key in spec.ActionKeys)
            {
                if (!handlers.HasAction(key))
                {
                    missing.Add("action '" + key + "'");
                }
            }

            if (missing.Count > 0)
            {
                throw new ArgumentException("behavior tree '" + spec.Id + "' uses handlers that are not added: " + string.Join(", ", missing), nameof(handlers));
            }

            Context = new BehaviorContext(blackboard, new BehaviorRandom(seed), spec.TicksPerSecond);
            _root = Build(spec.Root, spec, handlers);
        }

        public BehaviorTreeSpec Spec { get; }

        public BehaviorContext Context { get; }

        public Blackboard Blackboard => Context.Blackboard;

        public long TickCount { get; private set; }

        public BehaviorStatus? LastStatus { get; private set; }

        public bool IsRunning => _root.Running;

        public BehaviorStatus Tick()
        {
            Context.Tick = TickCount;
            var status = _root.Tick(Context);
            LastStatus = status;
            TickCount++;
            return status;
        }

        // 経った秒を刻みに直して回す。長い止まりの後に刻みを一度に回しきらないよう、一度に回す数は MaxTicksPerAdvance で止め、残りは捨てる。
        public int Advance(float deltaSeconds)
        {
            if (!SpecGuard.IsNonNegativeFinite(deltaSeconds))
            {
                throw new ArgumentOutOfRangeException(nameof(deltaSeconds), deltaSeconds, "deltaSeconds must be a non-negative finite number");
            }

            _pendingTicks += (double)deltaSeconds * Spec.TicksPerSecond;
            var due = (int)Math.Min(Math.Floor(_pendingTicks + 1e-6), int.MaxValue);
            if (due <= 0)
            {
                return 0;
            }

            var run = Math.Min(due, Spec.MaxTicksPerAdvance);
            _pendingTicks = due > run ? 0d : Math.Max(0d, _pendingTicks - run);
            for (var i = 0; i < run; i++)
            {
                Tick();
            }

            return run;
        }

        public void Reset()
        {
            _root.Halt(Context);
            _pendingTicks = 0d;
            LastStatus = null;
        }

        private static Node Build(BehaviorNodeSpec spec, BehaviorTreeSpec tree, BehaviorHandlers handlers)
        {
            switch (spec.Kind)
            {
                case BehaviorNodeKind.Sequence:
                    return new SequenceNode(BuildChildren(spec, tree, handlers), BehaviorStatus.Success);
                case BehaviorNodeKind.Selector:
                    return new SequenceNode(BuildChildren(spec, tree, handlers), BehaviorStatus.Failure);
                case BehaviorNodeKind.Parallel:
                    return new ParallelNode(BuildChildren(spec, tree, handlers), spec.SucceedOn, spec.FailOn);
                case BehaviorNodeKind.Condition:
                    return new ConditionNode(handlers.FindCondition(spec.Key), spec.Args);
                case BehaviorNodeKind.Action:
                    return new ActionNode(spec.Key, handlers.FindAction(spec.Key), spec.Args);
                case BehaviorNodeKind.Wait:
                    return new WaitNode(tree.TicksFor(spec.Seconds), tree.TicksFor(spec.RandomSeconds));
                case BehaviorNodeKind.Repeat:
                    return new RepeatNode(Build(spec.Children[0], tree, handlers), spec.Count);
                case BehaviorNodeKind.Invert:
                    return new InvertNode(Build(spec.Children[0], tree, handlers));
                default:
                    throw new ArgumentOutOfRangeException(nameof(spec), spec.Kind, "unknown behavior node kind");
            }
        }

        private static Node[] BuildChildren(BehaviorNodeSpec spec, BehaviorTreeSpec tree, BehaviorHandlers handlers)
        {
            var children = new Node[spec.Children.Count];
            for (var i = 0; i < children.Length; i++)
            {
                children[i] = Build(spec.Children[i], tree, handlers);
            }

            return children;
        }

        private abstract class Node
        {
            public bool Running { get; private set; }

            public BehaviorStatus Tick(BehaviorContext context)
            {
                var status = OnTick(context);
                Running = status == BehaviorStatus.Running;
                return status;
            }

            public void Halt(BehaviorContext context)
            {
                if (!Running)
                {
                    return;
                }

                Running = false;
                OnHalt(context);
            }

            // Running は前の刻みの結果のまま OnTick に来るので、false なら今回が始まりの刻み。
            protected abstract BehaviorStatus OnTick(BehaviorContext context);

            protected abstract void OnHalt(BehaviorContext context);
        }

        // 順に (Sequence) は子の成功で次へ、選ぶ (Selector) は子の失敗で次へ進む。進む結果だけが違うので 1 つの型で持つ。
        private sealed class SequenceNode : Node
        {
            private readonly Node[] _children;
            private readonly BehaviorStatus _advanceOn;
            private int _index;

            public SequenceNode(Node[] children, BehaviorStatus advanceOn)
            {
                _children = children;
                _advanceOn = advanceOn;
            }

            protected override BehaviorStatus OnTick(BehaviorContext context)
            {
                if (!Running)
                {
                    _index = 0;
                }

                while (_index < _children.Length)
                {
                    var status = _children[_index].Tick(context);
                    if (status == BehaviorStatus.Running)
                    {
                        return BehaviorStatus.Running;
                    }

                    if (status != _advanceOn)
                    {
                        _index = 0;
                        return status;
                    }

                    _index++;
                }

                _index = 0;
                return _advanceOn;
            }

            protected override void OnHalt(BehaviorContext context)
            {
                if (_index < _children.Length)
                {
                    _children[_index].Halt(context);
                }

                _index = 0;
            }
        }

        private sealed class ParallelNode : Node
        {
            private readonly Node[] _children;
            private readonly BehaviorStatus?[] _results;
            private readonly BehaviorParallelPolicy _succeedOn;
            private readonly BehaviorParallelPolicy _failOn;

            public ParallelNode(Node[] children, BehaviorParallelPolicy succeedOn, BehaviorParallelPolicy failOn)
            {
                _children = children;
                _results = new BehaviorStatus?[children.Length];
                _succeedOn = succeedOn;
                _failOn = failOn;
            }

            protected override BehaviorStatus OnTick(BehaviorContext context)
            {
                if (!Running)
                {
                    Array.Clear(_results, 0, _results.Length);
                }

                var successes = 0;
                var failures = 0;
                for (var i = 0; i < _children.Length; i++)
                {
                    if (_results[i] == null)
                    {
                        var status = _children[i].Tick(context);
                        if (status != BehaviorStatus.Running)
                        {
                            _results[i] = status;
                        }
                    }

                    if (_results[i] == BehaviorStatus.Success)
                    {
                        successes++;
                    }
                    else if (_results[i] == BehaviorStatus.Failure)
                    {
                        failures++;
                    }
                }

                // 同じ刻みで成功と失敗の決まりが両方満ちたら、失敗を先に見る。危ない行動を「成功した」と取り違えないため。
                if (Met(_failOn, failures))
                {
                    return Finish(context, BehaviorStatus.Failure);
                }

                if (Met(_succeedOn, successes))
                {
                    return Finish(context, BehaviorStatus.Success);
                }

                // 全部の子が終わってもどちらの決まりも満たさない (成功は All・失敗も All で結果が混ざった) なら、成功しきれなかったので失敗とする。
                if (successes + failures == _children.Length)
                {
                    return Finish(context, BehaviorStatus.Failure);
                }

                return BehaviorStatus.Running;
            }

            protected override void OnHalt(BehaviorContext context)
            {
                HaltChildren(context);
            }

            private bool Met(BehaviorParallelPolicy policy, int count)
            {
                return policy == BehaviorParallelPolicy.One ? count >= 1 : count == _children.Length;
            }

            private BehaviorStatus Finish(BehaviorContext context, BehaviorStatus status)
            {
                HaltChildren(context);
                return status;
            }

            private void HaltChildren(BehaviorContext context)
            {
                for (var i = 0; i < _children.Length; i++)
                {
                    _children[i].Halt(context);
                    _results[i] = null;
                }
            }
        }

        private sealed class ConditionNode : Node
        {
            private readonly Func<BehaviorContext, BehaviorArgs, bool> _condition;
            private readonly BehaviorArgs _args;

            public ConditionNode(Func<BehaviorContext, BehaviorArgs, bool> condition, BehaviorArgs args)
            {
                _condition = condition;
                _args = args;
            }

            protected override BehaviorStatus OnTick(BehaviorContext context)
            {
                return _condition(context, _args) ? BehaviorStatus.Success : BehaviorStatus.Failure;
            }

            protected override void OnHalt(BehaviorContext context)
            {
            }
        }

        private sealed class ActionNode : Node
        {
            private readonly string _key;
            private readonly BehaviorHandlers.ActionHandler _action;
            private readonly BehaviorArgs _args;

            public ActionNode(string key, BehaviorHandlers.ActionHandler action, BehaviorArgs args)
            {
                _key = key;
                _action = action;
                _args = args;
            }

            protected override BehaviorStatus OnTick(BehaviorContext context)
            {
                var status = _action.Tick(context, _args);
                if (status != BehaviorStatus.Success && status != BehaviorStatus.Failure && status != BehaviorStatus.Running)
                {
                    throw new InvalidOperationException("action '" + _key + "' returned " + status + ", which is not a BehaviorStatus");
                }

                return status;
            }

            protected override void OnHalt(BehaviorContext context)
            {
                _action.Halt?.Invoke(context, _args);
            }
        }

        private sealed class WaitNode : Node
        {
            private readonly int _ticks;
            private readonly int _randomTicks;
            private int _remaining;

            public WaitNode(int ticks, int randomTicks)
            {
                _ticks = ticks;
                _randomTicks = randomTicks;
            }

            protected override BehaviorStatus OnTick(BehaviorContext context)
            {
                if (!Running)
                {
                    var extra = _randomTicks > 0 ? context.Random.NextInt(Math.Min(_randomTicks, int.MaxValue - 1) + 1) : 0;
                    _remaining = (int)Math.Min((long)_ticks + extra, int.MaxValue);
                }

                if (_remaining <= 0)
                {
                    return BehaviorStatus.Success;
                }

                _remaining--;
                return BehaviorStatus.Running;
            }

            protected override void OnHalt(BehaviorContext context)
            {
                _remaining = 0;
            }
        }

        private sealed class RepeatNode : Node
        {
            private readonly Node _child;
            private readonly int _count;
            private int _done;

            public RepeatNode(Node child, int count)
            {
                _child = child;
                _count = count;
            }

            // 子が 1 刻みで成功し続けると同じ刻みの中で回り続けるので、子が 1 回終わるごとに刻みを返す。
            protected override BehaviorStatus OnTick(BehaviorContext context)
            {
                if (!Running)
                {
                    _done = 0;
                }

                var status = _child.Tick(context);
                if (status != BehaviorStatus.Success)
                {
                    return status;
                }

                _done++;
                return _count > 0 && _done >= _count ? BehaviorStatus.Success : BehaviorStatus.Running;
            }

            protected override void OnHalt(BehaviorContext context)
            {
                _child.Halt(context);
                _done = 0;
            }
        }

        private sealed class InvertNode : Node
        {
            private readonly Node _child;

            public InvertNode(Node child)
            {
                _child = child;
            }

            protected override BehaviorStatus OnTick(BehaviorContext context)
            {
                var status = _child.Tick(context);
                if (status == BehaviorStatus.Success)
                {
                    return BehaviorStatus.Failure;
                }

                return status == BehaviorStatus.Failure ? BehaviorStatus.Success : BehaviorStatus.Running;
            }

            protected override void OnHalt(BehaviorContext context)
            {
                _child.Halt(context);
            }
        }
    }
}

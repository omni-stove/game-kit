using System;
using System.Collections.Generic;

namespace GameKit.Core
{
    public sealed class BehaviorHandlers
    {
        private readonly Dictionary<string, Func<BehaviorContext, BehaviorArgs, bool>> _conditions =
            new Dictionary<string, Func<BehaviorContext, BehaviorArgs, bool>>(StringComparer.Ordinal);

        private readonly Dictionary<string, ActionHandler> _actions = new Dictionary<string, ActionHandler>(StringComparer.Ordinal);

        public IEnumerable<string> ConditionKeys => _conditions.Keys;

        public IEnumerable<string> ActionKeys => _actions.Keys;

        public void AddCondition(string key, Func<BehaviorContext, BehaviorArgs, bool> condition)
        {
            if (condition == null)
            {
                throw new ArgumentNullException(nameof(condition));
            }

            if (_conditions.ContainsKey(BlackboardLookup.Key(key)))
            {
                throw new ArgumentException("condition '" + key + "' is already added", nameof(key));
            }

            _conditions.Add(key, condition);
        }

        public void AddAction(string key, Func<BehaviorContext, BehaviorArgs, BehaviorStatus> tick)
        {
            AddAction(key, tick, null);
        }

        // halt は実行中の行動を親が打ち切ったときに呼ぶ。打ち切りに後始末の要らない行動は null を渡す。
        public void AddAction(string key, Func<BehaviorContext, BehaviorArgs, BehaviorStatus> tick, Action<BehaviorContext, BehaviorArgs> halt)
        {
            if (tick == null)
            {
                throw new ArgumentNullException(nameof(tick));
            }

            if (_actions.ContainsKey(BlackboardLookup.Key(key)))
            {
                throw new ArgumentException("action '" + key + "' is already added", nameof(key));
            }

            _actions.Add(key, new ActionHandler(tick, halt));
        }

        public bool HasCondition(string key) => _conditions.ContainsKey(BlackboardLookup.Key(key));

        public bool HasAction(string key) => _actions.ContainsKey(BlackboardLookup.Key(key));

        internal Func<BehaviorContext, BehaviorArgs, bool> FindCondition(string key) => _conditions.TryGetValue(key, out var found) ? found : null;

        internal ActionHandler FindAction(string key) => _actions.TryGetValue(key, out var found) ? found : null;

        internal sealed class ActionHandler
        {
            public ActionHandler(Func<BehaviorContext, BehaviorArgs, BehaviorStatus> tick, Action<BehaviorContext, BehaviorArgs> halt)
            {
                Tick = tick;
                Halt = halt;
            }

            public Func<BehaviorContext, BehaviorArgs, BehaviorStatus> Tick { get; }

            public Action<BehaviorContext, BehaviorArgs> Halt { get; }
        }
    }
}

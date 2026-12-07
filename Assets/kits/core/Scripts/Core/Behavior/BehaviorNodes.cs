using System.Collections.Generic;

namespace GameKit.Core
{
    // 既定の木をコードで短く書くための組み立ての部品。
    public static class BehaviorNodes
    {
        public static KeyValuePair<string, BlackboardValue> Arg(string name, float value)
        {
            return new KeyValuePair<string, BlackboardValue>(name, BlackboardValue.FromFloat(value));
        }

        public static KeyValuePair<string, BlackboardValue> Arg(string name, string text)
        {
            return new KeyValuePair<string, BlackboardValue>(name, BlackboardValue.FromText(text));
        }

        public static BehaviorNodeSpec Condition(string key, params KeyValuePair<string, BlackboardValue>[] args)
        {
            return BehaviorNodeSpec.Condition(key, new BehaviorArgs(args));
        }

        public static BehaviorNodeSpec Action(string key, params KeyValuePair<string, BlackboardValue>[] args)
        {
            return BehaviorNodeSpec.Action(key, new BehaviorArgs(args));
        }

        public static BehaviorNodeSpec Sequence(params BehaviorNodeSpec[] children)
        {
            return BehaviorNodeSpec.Sequence(children);
        }

        public static BehaviorNodeSpec Selector(params BehaviorNodeSpec[] children)
        {
            return BehaviorNodeSpec.Selector(children);
        }
    }
}

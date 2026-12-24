using System;
using System.Collections.Generic;

namespace GameKit.Core
{
    // 周回をまたいで残る点と開けた解放。周回の結果から何点を渡すかはゲームが決める。
    public sealed class RunMetaProgress
    {
        private readonly HashSet<string> _unlocked = new HashSet<string>(StringComparer.Ordinal);

        public RunMetaProgress(RunSpec spec, int points = 0, IEnumerable<string> unlocked = null)
        {
            Spec = spec ?? throw new ArgumentNullException(nameof(spec));
            Points = SpecGuard.NonNegative(points, nameof(points));
            if (unlocked != null)
            {
                foreach (var id in unlocked)
                {
                    var trimmed = SpecLists.Id(id, nameof(unlocked));
                    if (spec.FindUnlock(trimmed) == null)
                    {
                        throw new ArgumentException("unlocked names the unknown unlock '" + trimmed + "'", nameof(unlocked));
                    }

                    _unlocked.Add(trimmed);
                }
            }

            Unlocked = new RunUnlockSet(_unlocked);
        }

        public RunSpec Spec { get; }

        public int Points { get; private set; }

        // 次の周回を始めるときに渡す。
        public RunUnlockSet Unlocked { get; private set; }

        public bool IsUnlocked(string id)
        {
            return Unlocked.Contains(id);
        }

        // 溢れた分は上限で止める。点が負に回ると、何も開けていないのに開けられなくなるため。
        public void AddPoints(int amount)
        {
            SpecGuard.NonNegative(amount, nameof(amount));
            Points = amount > int.MaxValue - Points ? int.MaxValue : Points + amount;
        }

        public RunUnlockRefusal CheckUnlock(string id)
        {
            var unlock = Spec.FindUnlock(id);
            if (unlock == null)
            {
                return RunUnlockRefusal.UnknownUnlock;
            }

            if (_unlocked.Contains(unlock.Id))
            {
                return RunUnlockRefusal.AlreadyUnlocked;
            }

            foreach (var required in unlock.Requires)
            {
                if (!_unlocked.Contains(required))
                {
                    return RunUnlockRefusal.MissingPrerequisite;
                }
            }

            return Points < unlock.Cost ? RunUnlockRefusal.NotEnoughPoints : RunUnlockRefusal.None;
        }

        public RunUnlockRefusal Unlock(string id)
        {
            var refusal = CheckUnlock(id);
            if (refusal == RunUnlockRefusal.None)
            {
                var unlock = Spec.FindUnlock(id);
                Points -= unlock.Cost;
                _unlocked.Add(unlock.Id);
                Unlocked = new RunUnlockSet(_unlocked);
            }

            return refusal;
        }
    }
}

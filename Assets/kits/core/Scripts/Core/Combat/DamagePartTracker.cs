using System;

namespace GameKit.Core
{
    // 部位の一覧は的の種類ごとに共有するので、壊れ具合は的 1 体ごとにこちらで持つ。
    public sealed class DamagePartTracker
    {
        public const float NoPartMultiplier = 1f;

        private readonly int[] _remaining;

        public DamagePartTracker(DamagePartSet parts)
        {
            Parts = parts ?? throw new ArgumentNullException(nameof(parts));
            _remaining = new int[parts.Parts.Count];
            Restore();
        }

        public event Action<string> Broken;

        public DamagePartSet Parts { get; }

        public int Remaining(string partId)
        {
            return _remaining[IndexOf(partId)];
        }

        public bool IsBroken(string partId)
        {
            var index = IndexOf(partId);
            return Parts.Parts[index].Breakable && _remaining[index] == 0;
        }

        // 部位を分けない当たり判定もあるので、空か null は断らずに倍率を掛けない。
        public float Multiplier(string partId)
        {
            if (string.IsNullOrWhiteSpace(partId))
            {
                return NoPartMultiplier;
            }

            var index = IndexOf(partId);
            var part = Parts.Parts[index];
            return part.Breakable && _remaining[index] == 0 ? part.BrokenMultiplier : part.Multiplier;
        }

        // 壊れた瞬間に演出を出せるよう、その一撃で壊れたときだけ true を返す。
        public bool Hit(string partId, int damage)
        {
            if (damage < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(damage), damage, nameof(damage) + " must not be negative");
            }

            // Multiplier と同じく、部位を分けない当たりは壊す部位が無いので何もしない。
            if (string.IsNullOrWhiteSpace(partId))
            {
                return false;
            }

            var index = IndexOf(partId);
            if (_remaining[index] == 0 || damage == 0)
            {
                return false;
            }

            _remaining[index] = Math.Max(0, _remaining[index] - damage);
            if (_remaining[index] > 0)
            {
                return false;
            }

            Broken?.Invoke(Parts.Parts[index].Id);
            return true;
        }

        public void Restore()
        {
            for (var i = 0; i < _remaining.Length; i++)
            {
                _remaining[i] = Parts.Parts[i].Durability;
            }
        }

        private int IndexOf(string partId)
        {
            var part = Parts.Require(partId);
            for (var i = 0; i < _remaining.Length; i++)
            {
                if (ReferenceEquals(Parts.Parts[i], part))
                {
                    return i;
                }
            }

            throw new InvalidOperationException("the part '" + part.Id + "' is missing from its own set");
        }
    }
}

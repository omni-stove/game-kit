using System;
using System.Collections.Generic;

namespace GameKit.Core
{
    public sealed class Roster
    {
        private readonly RosterMember[] _members;

        public Roster(RosterSpec spec, IReadOnlyList<RosterMember> members, int activeIndex = 0)
        {
            Spec = spec ?? throw new ArgumentNullException(nameof(spec));
            if (members == null)
            {
                throw new ArgumentNullException(nameof(members));
            }

            if (members.Count == 0)
            {
                throw new ArgumentException("members must not be empty", nameof(members));
            }

            if (members.Count > spec.MaxMembers)
            {
                throw new ArgumentException("members must be at most " + spec.MaxMembers + " but were " + members.Count, nameof(members));
            }

            _members = new RosterMember[members.Count];
            var seen = new HashSet<string>(StringComparer.Ordinal);
            for (var i = 0; i < _members.Length; i++)
            {
                var member = members[i] ?? throw new ArgumentException("members[" + i + "] must not be null", nameof(members));
                if (!seen.Add(member.Id))
                {
                    throw new ArgumentException("member " + member.Id + " appears more than once", nameof(members));
                }

                _members[i] = member;
            }

            if (activeIndex < 0 || activeIndex >= _members.Length)
            {
                throw new ArgumentOutOfRangeException(nameof(activeIndex), activeIndex, "activeIndex must point at a member");
            }

            // 倒れたメンバーを出した状態で始めると、自動の交代も倒れた知らせも起きないまま戦闘に入ってしまう。
            if (_members[activeIndex].IsDown)
            {
                throw new ArgumentException("the starting member " + _members[activeIndex].Id + " is down", nameof(activeIndex));
            }

            ActiveIndex = activeIndex;
            foreach (var member in _members)
            {
                var watched = member;
                watched.HealthChanged += () => OnHealthChanged(watched);
            }
        }

        public event Action<RosterSwap> Swapped;

        public event Action<RosterMember> MemberDowned;

        public event Action Defeated;

        public RosterSpec Spec { get; }

        public IReadOnlyList<RosterMember> Members => _members;

        public int ActiveIndex { get; private set; }

        public RosterMember Active => _members[ActiveIndex];

        public float SwapCooldownRemaining { get; private set; }

        public bool IsDefeated { get; private set; }

        public int IndexOf(string memberId)
        {
            if (memberId == null)
            {
                throw new ArgumentNullException(nameof(memberId));
            }

            for (var i = 0; i < _members.Length; i++)
            {
                if (string.Equals(_members[i].Id, memberId, StringComparison.Ordinal))
                {
                    return i;
                }
            }

            return -1;
        }

        public RosterMember Find(string memberId)
        {
            var index = IndexOf(memberId);
            return index < 0 ? null : _members[index];
        }

        // 出ているメンバーの枠は使う側 (shooter の AbilityHost) が同じインスタンスを進めるので、ここで進めると二倍の速さで戻ってしまう。
        public void Tick(float deltaSeconds)
        {
            if (!SpecGuard.IsNonNegativeFinite(deltaSeconds))
            {
                throw new ArgumentOutOfRangeException(nameof(deltaSeconds), deltaSeconds, "deltaSeconds must not be negative and must be finite");
            }

            SwapCooldownRemaining = Math.Max(0f, SwapCooldownRemaining - deltaSeconds);
            for (var i = 0; i < _members.Length; i++)
            {
                if (i != ActiveIndex)
                {
                    _members[i].TickAbilities(deltaSeconds);
                }
            }
        }

        public RosterSwap TrySwap(string memberId)
        {
            return TrySwap(IndexOf(memberId));
        }

        public RosterSwap TrySwap(int index)
        {
            if (index < 0 || index >= _members.Length)
            {
                return RosterSwap.Refused(RosterSwapRefusal.UnknownMember, Active);
            }

            if (index == ActiveIndex)
            {
                return RosterSwap.Refused(RosterSwapRefusal.AlreadyActive, Active);
            }

            if (_members[index].IsDown)
            {
                return RosterSwap.Refused(RosterSwapRefusal.Down, Active);
            }

            // 自動で替えない設定で出ているメンバーが倒れたとき、待たせると倒れたまま操作できない間ができるので、クールダウンを見ない。
            if (SwapCooldownRemaining > 0f && !Active.IsDown)
            {
                return RosterSwap.Refused(RosterSwapRefusal.Cooldown, Active);
            }

            SwapCooldownRemaining = Spec.SwapCooldownSeconds;
            return SwapTo(index, false);
        }

        private RosterSwap SwapTo(int index, bool forced)
        {
            var outgoing = Active;
            ActiveIndex = index;
            var swap = new RosterSwap(RosterSwapRefusal.None, outgoing, _members[index], forced);
            Swapped?.Invoke(swap);
            return swap;
        }

        private void OnHealthChanged(RosterMember member)
        {
            if (!member.IsDown)
            {
                // 全員倒れた扱いを残し続けると、蘇生しても戦えないままになるので解く。
                IsDefeated = false;
                return;
            }

            MemberDowned?.Invoke(member);
            if (AllDown())
            {
                if (!IsDefeated)
                {
                    IsDefeated = true;
                    Defeated?.Invoke();
                }

                return;
            }

            if (!Spec.AutoSwapOnDown || !ReferenceEquals(member, Active))
            {
                return;
            }

            var next = NextStanding();
            if (next >= 0)
            {
                // 倒れて替えるのは手の交代ではないので、直後に手で選び直せるようクールダウンを始めない。
                SwapTo(next, true);
            }
        }

        private int NextStanding()
        {
            for (var step = 1; step < _members.Length; step++)
            {
                var index = (ActiveIndex + step) % _members.Length;
                if (!_members[index].IsDown)
                {
                    return index;
                }
            }

            return -1;
        }

        private bool AllDown()
        {
            foreach (var member in _members)
            {
                if (!member.IsDown)
                {
                    return false;
                }
            }

            return true;
        }
    }
}

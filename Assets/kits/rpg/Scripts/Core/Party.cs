using System;
using System.Collections.Generic;
using GameKit.Core;

namespace Rpg.Core
{
    public sealed class Party
    {
        private readonly Content _content;
        private readonly List<PartyMember> _members = new List<PartyMember>();
        private readonly PartyAilments _ailments;

        internal Party(Content content, PartyAilments ailments)
        {
            _content = content;
            _ailments = ailments;
            Members = _members.AsReadOnly();
        }

        public event Action Changed;

        public IReadOnlyList<PartyMember> Members { get; }

        public int MaxSize => _content.Rules.MaxPartySize;

        public bool IsFull => _members.Count >= MaxSize;

        public PartyMember Find(string memberId)
        {
            return SpecLists.FindById(_members, m => m.Id, memberId);
        }

        public PartyChange CanAdd(string memberId)
        {
            if (_content.FindMember(memberId) == null)
            {
                return PartyChange.UnknownMember;
            }

            if (Find(memberId) != null)
            {
                return PartyChange.AlreadyIn;
            }

            return IsFull ? PartyChange.Full : PartyChange.Done;
        }

        // 加わるときは仲間の Spec のレベルと装備で始める。抜けた仲間の育ちを残すかはゲームが決めるので、ここでは持たない。
        public PartyChange TryAdd(string memberId)
        {
            var result = CanAdd(memberId);
            if (result != PartyChange.Done)
            {
                return result;
            }

            _members.Add(PartyMember.Join(_content, _content.FindMember(memberId)));
            Changed?.Invoke();
            return PartyChange.Done;
        }

        // 保存には仲間にいる者の状態異常しか書かないので、外した者の分もここで消し、読み込み直した後と同じにする。
        public PartyChange Remove(string memberId)
        {
            var member = Find(memberId);
            if (member == null)
            {
                return PartyChange.NotIn;
            }

            _members.Remove(member);
            _ailments.Forget(member.Id);
            Changed?.Invoke();
            return PartyChange.Done;
        }

        internal void Replace(IReadOnlyList<PartyMember> members)
        {
            _members.Clear();
            _members.AddRange(members);
            Changed?.Invoke();
        }
    }
}

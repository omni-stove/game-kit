using System;
using System.Collections.Generic;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class RosterTests
    {
        private static readonly AbilitySpec _skill = new AbilitySpec(1, 10f, 5f, 0f);

        [Test]
        public void TickRunsOnlyTheBenchedMembersAbilityCooldowns()
        {
            var roster = Make(RosterSpec.Default, "a", "b");
            var active = roster.Members[0].Abilities[0];
            var benched = roster.Members[1].Abilities[0];
            active.TryStart();
            benched.TryStart();

            roster.Tick(2f);

            Assert.That(active.CooldownRemaining, Is.EqualTo(5f));
            Assert.That(benched.CooldownRemaining, Is.EqualTo(3f));
        }

        [Test]
        public void TickRunsDownTheSwapCooldown()
        {
            var roster = Make(new RosterSpec(swapCooldownSeconds: 2f), "a", "b");
            roster.TrySwap("b");

            roster.Tick(0.5f);

            Assert.That(roster.SwapCooldownRemaining, Is.EqualTo(1.5f));
        }

        [Test]
        public void ASwapKeepsTheSameAbilitySlots()
        {
            var roster = Make(RosterSpec.Default, "a", "b");
            var slot = roster.Members[1].Abilities[0];
            slot.TryStart();

            roster.TrySwap("b");

            Assert.That(roster.Active.Abilities[0], Is.SameAs(slot));
            Assert.That(slot.CooldownRemaining, Is.EqualTo(5f));
        }

        [Test]
        public void ASwapReturnsBothMembersAndRaisesSwapped()
        {
            var roster = Make(RosterSpec.Default, "a", "b", "c");
            var raised = new List<RosterSwap>();
            roster.Swapped += raised.Add;

            var swap = roster.TrySwap(2);

            Assert.That(swap.Succeeded, Is.True);
            Assert.That(swap.Refusal, Is.EqualTo(RosterSwapRefusal.None));
            Assert.That(swap.Outgoing.Id, Is.EqualTo("a"));
            Assert.That(swap.Incoming.Id, Is.EqualTo("c"));
            Assert.That(swap.Forced, Is.False);
            Assert.That(roster.Active.Id, Is.EqualTo("c"));
            Assert.That(roster.ActiveIndex, Is.EqualTo(2));
            Assert.That(raised.Count, Is.EqualTo(1));
            Assert.That(raised[0].Incoming.Id, Is.EqualTo("c"));
        }

        [Test]
        public void ASwapDuringTheSwapCooldownIsRefused()
        {
            var roster = Make(new RosterSpec(swapCooldownSeconds: 1f), "a", "b");
            var raised = 0;
            roster.TrySwap("b");
            roster.Swapped += _ => raised++;

            var refused = roster.TrySwap("a");
            roster.Tick(1f);
            var allowed = roster.TrySwap("a");

            Assert.That(refused.Refusal, Is.EqualTo(RosterSwapRefusal.Cooldown));
            Assert.That(refused.Incoming, Is.Null);
            Assert.That(allowed.Succeeded, Is.True);
            Assert.That(raised, Is.EqualTo(1));
        }

        [Test]
        public void ASwapToADownedMemberIsRefused()
        {
            var roster = Make(RosterSpec.Default, "a", "b");
            roster.Members[1].SetHealth(0);

            var swap = roster.TrySwap("b");

            Assert.That(swap.Refusal, Is.EqualTo(RosterSwapRefusal.Down));
            Assert.That(roster.Active.Id, Is.EqualTo("a"));
        }

        [Test]
        public void ASwapToTheActiveOrAnUnknownMemberIsRefused()
        {
            var roster = Make(RosterSpec.Default, "a", "b");

            Assert.That(roster.TrySwap("a").Refusal, Is.EqualTo(RosterSwapRefusal.AlreadyActive));
            Assert.That(roster.TrySwap(0).Refusal, Is.EqualTo(RosterSwapRefusal.AlreadyActive));
            Assert.That(roster.TrySwap("z").Refusal, Is.EqualTo(RosterSwapRefusal.UnknownMember));
            Assert.That(roster.TrySwap(2).Refusal, Is.EqualTo(RosterSwapRefusal.UnknownMember));
            Assert.That(roster.TrySwap(-1).Refusal, Is.EqualTo(RosterSwapRefusal.UnknownMember));
            Assert.Throws<ArgumentNullException>(() => roster.TrySwap(null));
        }

        [Test]
        public void TheActiveMemberFallingSwapsToTheNextStandingMember()
        {
            var roster = Make(RosterSpec.Default, "a", "b", "c");
            roster.Members[1].SetHealth(0);
            var downed = new List<string>();
            var swaps = new List<RosterSwap>();
            roster.MemberDowned += member => downed.Add(member.Id);
            roster.Swapped += swaps.Add;

            roster.Active.SetHealth(0);

            Assert.That(roster.Active.Id, Is.EqualTo("c"));
            Assert.That(downed.Count, Is.EqualTo(1));
            Assert.That(downed[0], Is.EqualTo("a"));
            Assert.That(swaps.Count, Is.EqualTo(1));
            Assert.That(swaps[0].Forced, Is.True);
            Assert.That(swaps[0].Outgoing.Id, Is.EqualTo("a"));
            Assert.That(roster.SwapCooldownRemaining, Is.EqualTo(0f));
            Assert.That(roster.IsDefeated, Is.False);
        }

        [Test]
        public void WithoutAutoSwapTheDownedMemberStaysAndASwapIgnoresTheCooldown()
        {
            var roster = Make(new RosterSpec(swapCooldownSeconds: 5f, autoSwapOnDown: false), "a", "b", "c");
            roster.TrySwap("b");

            roster.Active.SetHealth(0);

            Assert.That(roster.Active.Id, Is.EqualTo("b"));
            Assert.That(roster.TrySwap("c").Succeeded, Is.True);
        }

        [Test]
        public void EveryoneFallingDefeatsTheRosterOnce()
        {
            var roster = Make(RosterSpec.Default, "a", "b");
            var defeated = 0;
            roster.Defeated += () => defeated++;

            roster.Members[1].SetHealth(0);
            Assert.That(roster.IsDefeated, Is.False);
            roster.Active.SetHealth(0);

            Assert.That(roster.IsDefeated, Is.True);
            Assert.That(defeated, Is.EqualTo(1));
            Assert.That(roster.Active.Id, Is.EqualTo("a"));
        }

        [Test]
        public void ReviveAfterDefeatLiftsIt()
        {
            var roster = Make(RosterSpec.Default, "a", "b");
            roster.Members[1].SetHealth(0);
            roster.Active.SetHealth(0);

            roster.Members[1].SetHealth(10);

            Assert.That(roster.IsDefeated, Is.False);
            Assert.That(roster.TrySwap("b").Succeeded, Is.True);
        }

        [Test]
        public void HealthIsKeptPerMember()
        {
            var roster = Make(RosterSpec.Default, "a", "b");
            roster.Active.SetHealth(40);

            roster.TrySwap("b");

            Assert.That(roster.Find("a").Health, Is.EqualTo(40));
            Assert.That(roster.Active.Health, Is.EqualTo(100));
            Assert.That(roster.Find("z"), Is.Null);
        }

        [Test]
        public void ABadRosterIsRefused()
        {
            Assert.Throws<ArgumentException>(() => Make(new RosterSpec(maxMembers: 2), "a", "b", "c"));
            Assert.Throws<ArgumentException>(() => Make(RosterSpec.Default, "a", "a"));
            Assert.Throws<ArgumentException>(() => new Roster(RosterSpec.Default, Array.Empty<RosterMember>()));
            Assert.Throws<ArgumentOutOfRangeException>(() => new Roster(RosterSpec.Default, new[] { Member("a") }, 1));
            Assert.Throws<ArgumentException>(() => new Roster(RosterSpec.Default, new[] { new RosterMember("a", 100, 0, new[] { _skill }) }));
            Assert.Throws<ArgumentOutOfRangeException>(() => Make(RosterSpec.Default, "a").Tick(-1f));
        }

        [Test]
        public void ABadMemberIsRefused()
        {
            Assert.Throws<ArgumentException>(() => new RosterMember(" ", 100, new[] { _skill }));
            Assert.Throws<ArgumentOutOfRangeException>(() => new RosterMember("a", 0, new[] { _skill }));
            Assert.Throws<ArgumentOutOfRangeException>(() => new RosterMember("a", 100, 101, new[] { _skill }));
            Assert.Throws<ArgumentOutOfRangeException>(() => Member("a").SetHealth(-1));
            Assert.Throws<ArgumentOutOfRangeException>(() => Member("a").SetHealth(101));
        }

        private static Roster Make(RosterSpec spec, params string[] ids)
        {
            var members = new RosterMember[ids.Length];
            for (var i = 0; i < ids.Length; i++)
            {
                members[i] = Member(ids[i]);
            }

            return new Roster(spec, members);
        }

        private static RosterMember Member(string id)
        {
            return new RosterMember(id, 100, new[] { _skill });
        }
    }
}

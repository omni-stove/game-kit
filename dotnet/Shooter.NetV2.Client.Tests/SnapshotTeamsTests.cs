using System;
using System.Collections.Generic;
using GameKit.Core;
using GameKit.Net;
using NUnit.Framework;
using Shooter.Core;
using Shooter.Protocol;

namespace Shooter.NetV2.Tests
{
    public sealed class SnapshotTeamsTests
    {
        [Test]
        public void ACompleteSnapshotReplacesTheTeamsWithItsPlayers()
        {
            var snapshot = Snapshot(10);
            var teams = new Dictionary<int, Team> { [9] = Team.Alpha };

            var collected = SnapshotTeams.TryCollect(snapshot, teams);

            Assert.That(collected, Is.True);
            Assert.That(teams, Is.EquivalentTo(new Dictionary<int, Team> { [3] = Team.Bravo, [4] = Team.Alpha }));
        }

        [Test]
        public void ADeltaNotYetResolvedLeavesTheTeamsAsTheyWere()
        {
            var baseline = Snapshot(10);
            var current = Snapshot(11);
            current.Baseline = baseline;
            var writer = new MessageWriter();
            writer.WriteMessage(current);
            var delta = (SnapshotMessage)MatchMessages.CreateClientTable().Read(writer.AsSegment());
            var teams = new Dictionary<int, Team> { [9] = Team.Alpha };

            var collected = SnapshotTeams.TryCollect(delta, teams);

            Assert.That(delta.IsComplete, Is.False);
            Assert.That(collected, Is.False);
            Assert.That(teams, Is.EquivalentTo(new Dictionary<int, Team> { [9] = Team.Alpha }));
        }

        [Test]
        public void NoSnapshotOrNoTeamsIsRefused()
        {
            Assert.Throws<ArgumentNullException>(() => SnapshotTeams.TryCollect(null, new Dictionary<int, Team>()));
            Assert.Throws<ArgumentNullException>(() => SnapshotTeams.TryCollect(Snapshot(10), null));
        }

        private static SnapshotMessage Snapshot(int tick)
        {
            var snapshot = new SnapshotMessage { Tick = tick };
            snapshot.Match.Rules = MatchRulesSync.From(GameRules.Default);
            ref var bravo = ref snapshot.Players.Add();
            bravo.PlayerId = 3;
            bravo.Team = Team.Bravo;
            ref var alpha = ref snapshot.Players.Add();
            alpha.PlayerId = 4;
            alpha.Team = Team.Alpha;
            return snapshot;
        }
    }
}

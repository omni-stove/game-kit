using System.Linq;
using System.Reflection;
using NUnit.Framework;

namespace GameKit.Net.Tests
{
    public sealed class MessageIdRangeTests
    {
        [TestCase((ushort)0, MessageIdKind.None)]
        [TestCase((ushort)1, MessageIdKind.Connection)]
        [TestCase((ushort)15, MessageIdKind.Connection)]
        [TestCase((ushort)16, MessageIdKind.Request)]
        [TestCase((ushort)47, MessageIdKind.Request)]
        [TestCase((ushort)48, MessageIdKind.State)]
        [TestCase((ushort)63, MessageIdKind.State)]
        [TestCase((ushort)64, MessageIdKind.Event)]
        [TestCase(ushort.MaxValue, MessageIdKind.Event)]
        public void EachIdFallsInTheRangeOfItsKind(ushort id, MessageIdKind expected)
        {
            Assert.That(MessageIdRange.KindOf(id), Is.EqualTo(expected));
        }

        [Test]
        public void TheRangesFollowEachOtherWithoutAGap()
        {
            Assert.That(MessageIdRange.FirstConnection, Is.EqualTo(1));
            Assert.That(MessageIdRange.LastConnection, Is.EqualTo(15));
            Assert.That(MessageIdRange.FirstRequest, Is.EqualTo(MessageIdRange.LastConnection + 1));
            Assert.That(MessageIdRange.LastRequest, Is.EqualTo(47));
            Assert.That(MessageIdRange.FirstState, Is.EqualTo(MessageIdRange.LastRequest + 1));
            Assert.That(MessageIdRange.LastState, Is.EqualTo(63));
            Assert.That(MessageIdRange.FirstEvent, Is.EqualTo(MessageIdRange.LastState + 1));
        }

        // 古い版のクライアントがつないでも版の違いで断れるよう、接続の Id は番号を変えない
        [Test]
        public void TheConnectionIdsKeepTheirNumbersAndStayInTheConnectionRange()
        {
            Assert.That(ConnectionMessageIds.ConnectRequest, Is.EqualTo(1));
            Assert.That(ConnectionMessageIds.ConnectAccepted, Is.EqualTo(2));
            Assert.That(ConnectionMessageIds.ConnectRejected, Is.EqualTo(3));
            Assert.That(ConnectionMessageIds.ServerDisconnecting, Is.EqualTo(4));
            Assert.That(ConnectionMessageIds.NetStatsProbe, Is.EqualTo(5));
            Assert.That(ConnectionMessageIds.NetStatsEcho, Is.EqualTo(6));
            Assert.That(ConnectionMessageIds.AntiCheatToServer, Is.EqualTo(7));
            Assert.That(ConnectionMessageIds.AntiCheatToClient, Is.EqualTo(8));

            var ids = typeof(ConnectionMessageIds)
                .GetFields(BindingFlags.Public | BindingFlags.Static)
                .Select(f => (ushort)f.GetValue(null))
                .ToList();
            Assert.That(ids, Has.Count.EqualTo(8));
            Assert.That(ids, Is.Unique);
            Assert.That(ids.Select(MessageIdRange.KindOf), Is.All.EqualTo(MessageIdKind.Connection));
        }
    }
}

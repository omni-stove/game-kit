using System;
using System.Collections.Generic;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class IdTableTests
    {
        private static readonly Kind _worker = new Kind("worker");
        private static readonly Kind _archer = new Kind("archer");
        private static readonly string[] _archerAndWorkerIds = { "archer", "worker" };

        [Test]
        public void FindReturnsTheEntryWithTheId()
        {
            var table = Table(_worker, _archer);

            Assert.That(table.Find("worker"), Is.SameAs(_worker));
            Assert.That(table.Find("archer"), Is.SameAs(_archer));
        }

        [Test]
        public void FindRejectsAnUnknownIdAndNamesTheTable()
        {
            var table = Table(_worker);

            var e = Assert.Throws<ArgumentOutOfRangeException>(() => table.Find("Worker"));

            Assert.That(e.ParamName, Is.EqualTo("id"));
            Assert.That(e.ActualValue, Is.EqualTo("Worker"));
            Assert.That(e.Message, Does.StartWith("no entry with this id in the units"));
            Assert.Throws<ArgumentNullException>(() => table.Find(null));
        }

        [Test]
        public void TryFindAndContainsAnswerWithoutThrowing()
        {
            var table = Table(_worker);

            Assert.That(table.TryFind("worker", out var found), Is.True);
            Assert.That(found, Is.SameAs(_worker));
            Assert.That(table.TryFind("archer", out var missing), Is.False);
            Assert.That(missing, Is.Null);
            Assert.That(table.TryFind(null, out var none), Is.False);
            Assert.That(none, Is.Null);

            Assert.That(table.Contains("worker"), Is.True);
            Assert.That(table.Contains("archer"), Is.False);
            Assert.That(table.Contains(null), Is.False);
        }

        [Test]
        public void ItemsAndIdsKeepTheGivenOrder()
        {
            var table = Table(_archer, _worker);

            Assert.That(table.Items, Is.EqualTo(new[] { _archer, _worker }));
            Assert.That(table.Ids, Is.EqualTo(_archerAndWorkerIds));
            Assert.That(table.Count, Is.EqualTo(2));
            Assert.That(table.What, Is.EqualTo("units"));
            Assert.That(table.IdOf(_archer), Is.EqualTo("archer"));
        }

        [Test]
        public void TheTableDoesNotFollowTheSourceList()
        {
            var source = new List<Kind> { _worker };

            var table = new IdTable<Kind>(source, k => k.Id, "units", false);
            source.Add(_archer);

            Assert.That(table.Count, Is.EqualTo(1));
            Assert.That(table.Contains("archer"), Is.False);
        }

        [Test]
        public void AnEmptyListIsRejectedUnlessAllowed()
        {
            var e = Assert.Throws<ArgumentException>(() => new IdTable<Kind>(Array.Empty<Kind>(), k => k.Id, "units", false));

            Assert.That(e.ParamName, Is.EqualTo("items"));
            Assert.That(e.Message, Does.StartWith("units must list at least one entry"));

            var empty = new IdTable<Kind>(Array.Empty<Kind>(), k => k.Id, "units", true);

            Assert.That(empty.Count, Is.Zero);
            Assert.That(empty.Items, Is.Empty);
            Assert.That(empty.Ids, Is.Empty);
        }

        [Test]
        public void TheSameIdTwiceIsRejected()
        {
            var e = Assert.Throws<ArgumentException>(() => Table(_worker, new Kind("worker")));

            Assert.That(e.ParamName, Is.EqualTo("items"));
            Assert.That(e.Message, Does.StartWith("items contains the id 'worker' twice"));
        }

        [Test]
        public void NullEntriesAndEntriesWithoutAnIdAreRejected()
        {
            var withNull = Assert.Throws<ArgumentException>(() => Table(_worker, null));
            var withoutId = Assert.Throws<ArgumentException>(() => Table(_worker, new Kind(null)));

            Assert.That(withNull.Message, Does.StartWith("items must not contain null"));
            Assert.That(withoutId.ParamName, Is.EqualTo("items"));
            Assert.That(withoutId.Message, Does.StartWith("items has an entry without an id"));
        }

        [Test]
        public void TheGivenParamNameNamesTheList()
        {
            var twice = Assert.Throws<ArgumentException>(
                () => new IdTable<Kind>(new[] { _worker, new Kind("worker") }, k => k.Id, "units", true, "roster"));
            var withNull = Assert.Throws<ArgumentException>(() => new IdTable<Kind>(new[] { _worker, null }, k => k.Id, "units", true, "roster"));
            var withoutId = Assert.Throws<ArgumentException>(() => new IdTable<Kind>(new[] { new Kind(null) }, k => k.Id, "units", true, "roster"));
            var empty = Assert.Throws<ArgumentException>(() => new IdTable<Kind>(Array.Empty<Kind>(), k => k.Id, "units", false, "roster"));

            Assert.That(twice.ParamName, Is.EqualTo("roster"));
            Assert.That(twice.Message, Does.StartWith("roster contains the id 'worker' twice"));
            Assert.That(withNull.ParamName, Is.EqualTo("roster"));
            Assert.That(withNull.Message, Does.StartWith("roster must not contain null"));
            Assert.That(withoutId.Message, Does.StartWith("roster has an entry without an id"));
            Assert.That(empty.ParamName, Is.EqualTo("roster"));
            Assert.That(empty.Message, Does.StartWith("units must list at least one entry"));
            Assert.Throws<ArgumentException>(() => new IdTable<Kind>(new[] { _worker }, k => k.Id, "units", true, " "));
        }

        [Test]
        public void MissingArgumentsAreRefused()
        {
            Assert.Throws<ArgumentNullException>(() => new IdTable<Kind>(null, k => k.Id, "units", true));
            Assert.Throws<ArgumentNullException>(() => new IdTable<Kind>(new[] { _worker }, null, "units", true));
            Assert.Throws<ArgumentException>(() => new IdTable<Kind>(new[] { _worker }, k => k.Id, " ", true));
            Assert.Throws<ArgumentNullException>(() => Table(_worker).IdOf(null));
        }

        private static IdTable<Kind> Table(params Kind[] kinds)
        {
            return new IdTable<Kind>(kinds, k => k.Id, "units", false);
        }

        private sealed class Kind
        {
            public Kind(string id)
            {
                Id = id;
            }

            public string Id { get; }
        }
    }
}

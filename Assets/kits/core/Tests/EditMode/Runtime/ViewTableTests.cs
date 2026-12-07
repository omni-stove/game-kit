using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace GameKit.Runtime.Tests
{
    public sealed class ViewTableTests
    {
        private static readonly int[] _keptKeys = { 1, 3 };

        private readonly List<GameObject> _made = new List<GameObject>();

        [TearDown]
        public void TearDown()
        {
            foreach (var made in _made)
            {
                if (made != null)
                {
                    Object.DestroyImmediate(made);
                }
            }

            _made.Clear();
        }

        [Test]
        public void TheViewsNotKeptSinceTheLastSweepAreDestroyed()
        {
            var table = NewTable();
            var a = Make("A");
            var b = Make("B");
            var c = Make("C");
            table.Add(1, a);
            table.Add(2, b);
            table.Add(3, c);
            Assert.That(table.RemoveUnkept(), Is.EqualTo(0), "everything was just added");

            Assert.That(table.TryKeep(1, out var kept), Is.True);
            Assert.That(kept, Is.SameAs(a));
            Assert.That(table.TryKeep(3, out _), Is.True);

            Assert.That(table.RemoveUnkept(), Is.EqualTo(1));
            Assert.That(b == null, Is.True, "the gone view's object is destroyed");
            Assert.That(a == null, Is.False);
            Assert.That(c == null, Is.False);
            Assert.That(table.Count, Is.EqualTo(2));
            Assert.That(table.Contains(2), Is.False);
            Assert.That(table.Keys, Is.EquivalentTo(_keptKeys));
        }

        [Test]
        public void TheMarksAreClearedByEverySweep()
        {
            var table = NewTable();
            var a = Make("A");
            table.Add(1, a);
            table.RemoveUnkept();

            Assert.That(table.RemoveUnkept(), Is.EqualTo(1), "a key kept in the last frame must be kept again");
            Assert.That(a == null, Is.True);
            Assert.That(table.Count, Is.EqualTo(0));
        }

        [Test]
        public void TryGetDoesNotKeep()
        {
            var table = NewTable();
            var a = Make("A");
            table.Add(1, a);
            table.RemoveUnkept();

            Assert.That(table.TryGet(1, out var found), Is.True);
            Assert.That(found, Is.SameAs(a));
            Assert.That(table.TryKeep(2, out var missing), Is.False);
            Assert.That(missing, Is.Null);

            Assert.That(table.RemoveUnkept(), Is.EqualTo(1));
        }

        [Test]
        public void ClearDestroysEveryView()
        {
            var table = NewTable();
            var a = Make("A");
            var b = Make("B");
            table.Add(1, a);
            table.Add(2, b);

            table.Clear();

            Assert.That(table.Count, Is.EqualTo(0));
            Assert.That(a == null && b == null, Is.True);
            Assert.That(table.RemoveUnkept(), Is.EqualTo(0));
        }

        [Test]
        public void RemoveDestroysOneView()
        {
            var table = NewTable();
            var a = Make("A");
            var b = Make("B");
            table.Add(1, a);
            table.Add(2, b);

            Assert.That(table.Remove(1), Is.True);
            Assert.That(table.Remove(1), Is.False);
            Assert.That(a == null, Is.True);
            Assert.That(table.RemoveUnkept(), Is.EqualTo(0), "the removed key's mark goes with it");
            Assert.That(b == null, Is.False);
        }

        [Test]
        public void AViewDestroyedElsewhereIsDroppedWithoutError()
        {
            var table = NewTable();
            var a = Make("A");
            table.Add(1, a);
            table.RemoveUnkept();
            Object.DestroyImmediate(a.gameObject);

            Assert.That(() => table.RemoveUnkept(), Throws.Nothing);
            Assert.That(table.Count, Is.EqualTo(0));
        }

        [Test]
        public void AViewThatIsNotAUnityObjectIsDestroyedThroughTheSelector()
        {
            var table = new ViewTable<string, Holder>(holder => holder.Root);
            var root = Make("Root").gameObject;
            table.Add("x", new Holder(root));
            table.Add("y", new Holder(null));
            table.RemoveUnkept();

            Assert.That(table.RemoveUnkept(), Is.EqualTo(2));
            Assert.That(root == null, Is.True);
        }

        [Test]
        public void TheKeyComparerIsUsed()
        {
            var table = new ViewTable<string, Transform>(view => view.gameObject, StringComparer.OrdinalIgnoreCase);
            table.Add("Enemy", Make("A"));

            Assert.That(table.TryKeep("ENEMY", out _), Is.True);
            Assert.That(table.RemoveUnkept(), Is.EqualTo(0));
        }

        [Test]
        public void ABadAddIsRefused()
        {
            var table = NewTable();
            table.Add(1, Make("A"));

            Assert.Throws<ArgumentException>(() => table.Add(1, Make("B")));
            Assert.Throws<ArgumentNullException>(() => table.Add(2, null));
            Assert.Throws<ArgumentNullException>(() => new ViewTable<int, Transform>(null));
            Assert.That(table.Views.Single().name, Is.EqualTo("A"));
        }

        private static ViewTable<int, Transform> NewTable()
        {
            return new ViewTable<int, Transform>(view => view.gameObject);
        }

        private Transform Make(string name)
        {
            var made = new GameObject(name);
            _made.Add(made);
            return made.transform;
        }

        private sealed class Holder
        {
            public Holder(GameObject root)
            {
                Root = root;
            }

            public GameObject Root { get; }
        }
    }
}

using System;
using System.Collections.Generic;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    public sealed class TextLookupTests
    {
        private static readonly string[] _expectedReloading = { "hud.reloading" };
        private static readonly string[] _expectedAlpha = { "hud.team.alpha" };

        [Test]
        public void WithoutASourceTheKeyIsShown()
        {
            var lookup = new TextLookup(null);

            Assert.That(lookup.Get("hud.reloading"), Is.EqualTo("hud.reloading"));
            Assert.That(lookup.Format("hud.respawn", 3), Is.EqualTo("hud.respawn"));
            Assert.That(lookup.Resolve(new LocalizedText("hud.respawn", 3)), Is.EqualTo("hud.respawn"));
            Assert.That(lookup.Resolve(LocalizedText.Literal("01:30")), Is.EqualTo("01:30"));
            Assert.That(lookup.Resolve(default), Is.Empty);
        }

        [Test]
        public void ASourceReturningNullShowsTheKey()
        {
            var lookup = new TextLookup(() => null);

            Assert.That(lookup.Get("hud.reloading"), Is.EqualTo("hud.reloading"));
            Assert.That(lookup.Format("hud.respawn", 3), Is.EqualTo("hud.respawn"));
            Assert.That(lookup.Resolve(new LocalizedText("hud.reloading")), Is.EqualTo("hud.reloading"));
        }

        [Test]
        public void SourceIsTheFunctionItWasGiven()
        {
            Func<ITextSource> source = () => null;

            Assert.That(ReferenceEquals(new TextLookup(source).Source, source), Is.True);
            Assert.That(new TextLookup(null).Source == null, Is.True);
        }

        [Test]
        public void FormatResolvesLocalizedTextArgumentsWithoutChangingTheCallersArray()
        {
            var table = new StringTable(new[]
            {
                new KeyValuePair<string, string>("mode.guardian.leader", "{0} リーダー {1}"),
                new KeyValuePair<string, string>("hud.team.bravo", "BRAVO"),
            });
            var lookup = new TextLookup(() => table);
            var args = new object[] { new LocalizedText("hud.team.bravo"), "生存" };

            Assert.That(lookup.Format("mode.guardian.leader", args), Is.EqualTo("BRAVO リーダー 生存"));
            Assert.That(args[0], Is.EqualTo(new LocalizedText("hud.team.bravo")));
        }

        [Test]
        public void TheSourceIsAskedOnEveryLookup()
        {
            var japanese = Table("リロード中");
            var english = Table("Reloading");
            var current = japanese;
            var lookup = new TextLookup(() => current);

            Assert.That(lookup.Resolve(new LocalizedText("hud.reloading")), Is.EqualTo("リロード中"));
            Assert.That(lookup.Get("hud.reloading"), Is.EqualTo("リロード中"));

            current = english;

            Assert.That(lookup.Resolve(new LocalizedText("hud.reloading")), Is.EqualTo("Reloading"));
            Assert.That(lookup.Get("hud.reloading"), Is.EqualTo("Reloading"));
        }

        [Test]
        public void NullArgumentsAreRejected()
        {
            var lookup = new TextLookup(null);

            Assert.Throws<ArgumentNullException>(() => lookup.Get(null));
            Assert.Throws<ArgumentNullException>(() => lookup.Format(null, 1));
            Assert.Throws<ArgumentNullException>(() => lookup.Format("hud.respawn", null));
        }

        [Test]
        public void AnyTextSourceCanStandInForTheStringTable()
        {
            var source = new UpperCaseSource();
            var lookup = new TextLookup(() => source);

            Assert.That(lookup.Get("hud.reloading"), Is.EqualTo("HUD.RELOADING"));
            Assert.That(lookup.Resolve(new LocalizedText("hud.reloading")), Is.EqualTo("HUD.RELOADING"));
            Assert.That(source.Resolved, Is.EqualTo(_expectedReloading));
        }

        [Test]
        public void FormatResolvesNestedTextsThroughTheGivenSourceBeforeFormatting()
        {
            var source = new UpperCaseSource();
            var lookup = new TextLookup(() => source);

            Assert.That(lookup.Format("hud.wins", new LocalizedText("hud.team.alpha"), 3), Is.EqualTo("HUD.WINS(HUD.TEAM.ALPHA,3)"));
            Assert.That(source.Resolved, Is.EqualTo(_expectedAlpha));
        }

        [Test]
        public void FormatPassesTheCallersArrayAsIsWhenNothingIsNested()
        {
            var source = new UpperCaseSource();
            var lookup = new TextLookup(() => source);
            var args = new object[] { "a", 1 };

            Assert.That(lookup.Format("hud.value", args), Is.EqualTo("HUD.VALUE(a,1)"));
            Assert.That(source.LastArgs, Is.SameAs(args));
            Assert.That(source.Resolved, Is.Empty);
        }

        [Test]
        public void FormatPluralGoesThroughTheSourceAndShowsTheKeyWithoutOne()
        {
            var table = StringTable.Merge(
                new[] { new StringTable(new Dictionary<string, string> { ["enemy.left.few"] = "{0} врага {1}", ["team.alpha"] = "Альфа" }) },
                null,
                LanguageRulesFixture.Rules("ru"));

            Assert.That(new TextLookup(() => table).FormatPlural("enemy.left", 3, 3, new LocalizedText("team.alpha")), Is.EqualTo("3 врага Альфа"));
            Assert.That(new TextLookup(() => table).Resolve(LocalizedText.Plural("enemy.left", 2, 2, "x")), Is.EqualTo("2 врага x"));
            Assert.That(new TextLookup(null).FormatPlural("enemy.left", 3, 3), Is.EqualTo("enemy.left"));
            Assert.That(new TextLookup(() => null).FormatPlural("enemy.left", 3), Is.EqualTo("enemy.left"));
        }

        [Test]
        public void FormatPluralResolvesNestedTextsThroughAnySource()
        {
            var source = new UpperCaseSource();
            var lookup = new TextLookup(() => source);

            Assert.That(lookup.FormatPlural("hud.kills", 2, new LocalizedText("hud.team.alpha"), 2), Is.EqualTo("HUD.KILLS[2](HUD.TEAM.ALPHA,2)"));
            Assert.That(source.Resolved, Is.EqualTo(_expectedAlpha));
            Assert.Throws<ArgumentNullException>(() => lookup.FormatPlural(null, 1));
            Assert.Throws<ArgumentNullException>(() => lookup.FormatPlural("a", 1, null));
        }

        private static StringTable Table(string reloading)
        {
            return new StringTable(new[] { new KeyValuePair<string, string>("hud.reloading", reloading) });
        }

        // StringTable 以外の引き先でも TextLookup が同じに振る舞うかを見るため、キーを大文字にして返すだけの引き先を使う。
        private sealed class UpperCaseSource : ITextSource
        {
            public List<string> Resolved { get; } = new List<string>();

            public object[] LastArgs { get; private set; }

            public bool Contains(string key)
            {
                return true;
            }

            public string Get(string key)
            {
                return key.ToUpperInvariant();
            }

            public string Format(string key, params object[] args)
            {
                LastArgs = args;
                return Get(key) + "(" + string.Join(",", args) + ")";
            }

            public string FormatPlural(string key, PluralOperands count, params object[] args)
            {
                LastArgs = args;
                return Get(key) + "[" + count.N.ToString(System.Globalization.CultureInfo.InvariantCulture) + "](" + string.Join(",", args) + ")";
            }

            public string Resolve(LocalizedText text)
            {
                Resolved.Add(text.Key);
                return Get(text.Key);
            }
        }
    }
}

using GameKit.Core;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace GameKit.Runtime.Tests
{
    public sealed class LoadingCurtainTests
    {
        private GameObject _host;
        private LoadingCurtain _curtain;

        [SetUp]
        public void SetUp()
        {
            _host = new GameObject("LoadingCurtainTests");
            _curtain = _host.AddComponent<LoadingCurtain>();
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_host);
        }

        [Test]
        public void ItIsALoadingScreen()
        {
            Assert.That(_curtain, Is.InstanceOf<ILoadingScreen>());
            Assert.That(LoadingCurtain.ObjectName, Is.EqualTo("LoadingCurtain"));
        }

        [Test]
        public void ItLooksLikeTheCurtainItReplaces()
        {
            Assert.That(LoadingCurtain.BarHeight, Is.EqualTo(6f));
            Assert.That(LoadingCurtain.BarMargin, Is.EqualTo(24f));
            Assert.That(LoadingCurtain.GuiDepth, Is.EqualTo(-1000));
            Assert.That(LoadingCurtain.CurtainColor, Is.EqualTo(Color.black));
            Assert.That(LoadingCurtain.BarColor, Is.EqualTo(new Color(1f, 1f, 1f, 0.8f)));
        }

        [Test]
        public void ShowKeepsTheDarknessAndTheProgress()
        {
            _curtain.Show(0.25f, 0.5f);

            Assert.That(_curtain.Darkness, Is.EqualTo(0.25f));
            Assert.That(_curtain.Progress, Is.EqualTo(0.5f));
        }

        [TestCase(-1f, 2f, 0f, 1f)]
        [TestCase(3f, -0.5f, 1f, 0f)]
        public void ShowClampsBetweenZeroAndOne(float darkness, float progress, float expectedDarkness, float expectedProgress)
        {
            _curtain.Show(darkness, progress);

            Assert.That(_curtain.Darkness, Is.EqualTo(expectedDarkness));
            Assert.That(_curtain.Progress, Is.EqualTo(expectedProgress));
        }

        [TestCase(1f, 0.5f, true)]
        [TestCase(1f, 0f, false)]
        [TestCase(0.99f, 0.5f, false)]
        [TestCase(0f, 1f, false)]
        public void TheBarShowsOnlyOnceTheScreenIsDark(float darkness, float progress, bool expected)
        {
            Assert.That(LoadingCurtain.ShowsBar(darkness, progress), Is.EqualTo(expected));
        }

        [Test]
        public void TheCurtainCoversTheScreen()
        {
            Assert.That(LoadingCurtain.CurtainRect(800f, 600f), Is.EqualTo(new Rect(0f, 0f, 800f, 600f)));
        }

        [TestCase(0.5f, 376f)]
        [TestCase(1f, 752f)]
        [TestCase(2f, 752f)]
        [TestCase(0f, 0f)]
        public void TheBarGrowsWithTheProgressAboveTheBottomEdge(float progress, float expectedWidth)
        {
            var bar = LoadingCurtain.BarRect(800f, 600f, progress);

            Assert.That(bar.x, Is.EqualTo(24f));
            Assert.That(bar.y, Is.EqualTo(570f));
            Assert.That(bar.width, Is.EqualTo(expectedWidth).Within(1e-4f));
            Assert.That(bar.height, Is.EqualTo(6f));
        }

        [Test]
        public void ANarrowScreenHasNoNegativeBar()
        {
            Assert.That(LoadingCurtain.BarRect(30f, 600f, 1f).width, Is.EqualTo(0f));
        }

        [Test]
        public void TheHintSitsBelowTheMiddle()
        {
            var hint = LoadingCurtain.HintRect(800f, 600f);

            Assert.That(hint.x, Is.EqualTo(24f));
            Assert.That(hint.y, Is.EqualTo(300f));
            Assert.That(hint.width, Is.EqualTo(752f));
            Assert.That(hint.height, Is.EqualTo(180f).Within(1e-4f));
        }

        [Test]
        public void ThereIsNoHintAtFirst()
        {
            Assert.That(_curtain.Hint, Is.Null);
            Assert.That(_curtain.HintKey, Is.Null);
            Assert.That(_curtain.HintText, Is.Null);
        }

        [Test]
        public void AGivenHintIsShownAsIs()
        {
            _curtain.Hint = "Press Enter to restart";

            Assert.That(_curtain.HintText, Is.EqualTo("Press Enter to restart"));
        }

        [Test]
        public void AHintKeyIsLookedUpInTheTable()
        {
            _curtain.Use(new TextLookup(() => new StubTextSource("hint.restart", "Enter で始め直す")));
            _curtain.HintKey = "hint.restart";

            Assert.That(_curtain.HintText, Is.EqualTo("Enter で始め直す"));
        }

        [Test]
        public void WithoutATableTheKeyItselfIsShown()
        {
            _curtain.HintKey = "hint.restart";

            Assert.That(_curtain.HintText, Is.EqualTo("hint.restart"));
        }

        [Test]
        public void TheLastOfHintAndKeyWins()
        {
            _curtain.Hint = "text";
            _curtain.HintKey = "hint.key";

            Assert.That(_curtain.Hint, Is.Null);
            Assert.That(_curtain.HintText, Is.EqualTo("hint.key"));

            _curtain.Hint = "text";

            Assert.That(_curtain.HintKey, Is.Null);
            Assert.That(_curtain.HintText, Is.EqualTo("text"));
        }

        [Test]
        public void ClearHintRemovesBoth()
        {
            _curtain.HintKey = "hint.key";

            _curtain.ClearHint();

            Assert.That(_curtain.HintText, Is.Null);
        }

        [TestCase(null, null, null)]
        [TestCase("", "", null)]
        [TestCase("text", "key", "text")]
        [TestCase("", "key", "key")]
        public void TheHintTextPrefersTheGivenText(string hint, string key, string expected)
        {
            Assert.That(LoadingCurtain.HintTextOf(hint, key, null), Is.EqualTo(expected));
        }

        private sealed class StubTextSource : ITextSource
        {
            private readonly string _key;
            private readonly string _text;

            public StubTextSource(string key, string text)
            {
                _key = key;
                _text = text;
            }

            public bool Contains(string key)
            {
                return key == _key;
            }

            public string Get(string key)
            {
                return key == _key ? _text : key;
            }

            public string Format(string key, params object[] args)
            {
                return Get(key);
            }

            public string FormatPlural(string key, PluralOperands count, params object[] args)
            {
                return Get(key);
            }

            public string Resolve(LocalizedText text)
            {
                return Get(text.Key);
            }
        }
    }
}

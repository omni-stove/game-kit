using System;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class AutoPauseJsonTests
    {
        private const string _source = "auto-pause.json";

        private static readonly string[] _expectedItemNames = { "onFocusLost", "onAppSuspended", "onControllerLost" };

        [Test]
        public void ReadsEveryItem()
        {
            var spec = AutoPauseJson.Parse("{\"onFocusLost\": false, \"onAppSuspended\": true, \"onControllerLost\": false}", _source);

            Assert.That(spec.OnFocusLost, Is.False);
            Assert.That(spec.OnAppSuspended, Is.True);
            Assert.That(spec.OnControllerLost, Is.False);
        }

        [Test]
        public void LeftOutItemsUseTheDefaults()
        {
            var empty = AutoPauseJson.Parse("{}", _source);
            var onlyFocus = AutoPauseJson.Parse("{\"onFocusLost\": false}", _source);

            Assert.That(empty.OnFocusLost, Is.True);
            Assert.That(empty.OnAppSuspended, Is.True);
            Assert.That(empty.OnControllerLost, Is.True);

            Assert.That(onlyFocus.OnFocusLost, Is.False);
            Assert.That(onlyFocus.OnAppSuspended, Is.True);
            Assert.That(onlyFocus.OnControllerLost, Is.True);
        }

        [Test]
        public void TheItemNamesAreTheConstructorArguments()
        {
            Assert.That(AutoPauseJson.ItemNames, Is.EqualTo(_expectedItemNames));
            Assert.That(AutoPauseJson.ResourcePath, Is.EqualTo("Tuning/auto-pause"));
        }

        [Test]
        public void ABadValueNamesItsItem()
        {
            var textFocus = Reject("{\"onFocusLost\": \"yes\"}");
            var numberSuspend = Reject("{\"onAppSuspended\": 1}");
            var nullController = Reject("{\"onControllerLost\": null}");
            var unknown = Reject("{\"onFocusLoss\": true}");

            Assert.That(textFocus.Item, Is.EqualTo("onFocusLost"));
            Assert.That(numberSuspend.Item, Is.EqualTo("onAppSuspended"));
            Assert.That(nullController.Item, Is.EqualTo("onControllerLost"));
            Assert.That(unknown.Item, Is.EqualTo("onFocusLoss"));
        }

        [Test]
        public void BrokenJsonIsRefused()
        {
            Assert.Throws<TuningJsonException>(() => AutoPauseJson.Parse("{\"onFocusLost\": ", _source));
            Assert.Throws<TuningJsonException>(() => AutoPauseJson.Parse("[]", _source));
            Assert.Throws<ArgumentNullException>(() => AutoPauseJson.Parse(null, _source));
        }

        private static TuningJsonException Reject(string json)
        {
            return Assert.Throws<TuningJsonException>(() => AutoPauseJson.Parse(json, _source));
        }
    }
}

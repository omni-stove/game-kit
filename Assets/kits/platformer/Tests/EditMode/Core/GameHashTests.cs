using NUnit.Framework;

namespace Platformer.Core.Tests
{
    // Unity の EditMode テストと dotnet/Platformer.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class GameHashTests
    {
        [Test]
        public void TwoGamesFedTheSameInputsHashTheSame()
        {
            var a = new Game(Content.Default);
            var b = new Game(Content.Default);

            TestContent.Frames(a, new InputFrame(1f, false, false, false), 30);
            TestContent.Frames(b, new InputFrame(1f, false, false, false), 30);

            Assert.That(GameHash.Of(a), Is.EqualTo(GameHash.Of(b)));
        }

        [Test]
        public void MovingThePlayerChangesTheHash()
        {
            var a = new Game(Content.Default);
            var b = new Game(Content.Default);

            TestContent.Frames(a, new InputFrame(1f, false, false, false), 30);
            TestContent.Frames(b, new InputFrame(1f, false, false, false), 31);

            Assert.That(GameHash.Of(a), Is.Not.EqualTo(GameHash.Of(b)));
        }

        [Test]
        public void HealthAbilitiesAndEnemiesAreInTheHash()
        {
            var game = new Game(Content.Default);
            var start = GameHash.Of(game);

            game.Health.TakeDamage(1);
            var hurt = GameHash.Of(game);
            game.Player.Abilities.Add(AbilityCatalog.DashId);
            var dash = GameHash.Of(game);
            game.Enemies[0].Health.TakeDamage(1);
            var enemy = GameHash.Of(game);

            Assert.That(hurt, Is.Not.EqualTo(start));
            Assert.That(dash, Is.Not.EqualTo(hurt));
            Assert.That(enemy, Is.Not.EqualTo(dash));
        }

        [Test]
        public void TheContentHashTellsAMissingFileFromAnEmptyOne()
        {
            Assert.That(GameHash.Content(TestContent.Of<string>(null, "b")), Is.Not.EqualTo(GameHash.Content(TestContent.Of(string.Empty, "b"))));
            var first = GameHash.Content(TestContent.Of("a", "b"));
            Assert.That(GameHash.Content(TestContent.Of("a", "b")), Is.EqualTo(first));
            Assert.That(GameHash.Content(TestContent.Of("a", "b")), Is.Not.EqualTo(GameHash.Content(TestContent.Of("b", "a"))));
        }
    }
}

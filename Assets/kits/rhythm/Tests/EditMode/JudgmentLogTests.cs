using System;
using System.Collections.Generic;
using NUnit.Framework;
using Rhythm.Core;
using Rhythm.Runtime;
using static Rhythm.Tests.TestCharts;

namespace Rhythm.Tests
{
    public sealed class JudgmentLogTests
    {
        [Test]
        public void EveryJudgmentAndTheEndAreLoggedWithTheTag()
        {
            var lines = new List<string>();
            var game = GameOf(Tap("a", 0, 1.0), Tap("b", 1, 2.0));
            using (new JudgmentLog(game, lines.Add))
            {
                // 拍 1 は 0.5 秒。1/32 拍 (15.625ms) 早く叩く。
                game.Press(0, 1.0 - (1.0 / 32.0));
                game.Advance(4.0);
            }

            Assert.That(lines, Is.EqualTo(new[]
            {
                "[Rhythm] perfect press note 'a' lane 0 offset -15.6ms combo 1",
                "[Rhythm] miss press note 'b' lane 1 offset +1000.0ms combo 0",
                "[Rhythm] ended lost score 1000 max combo 1 misses 1",
            }));
        }

        [Test]
        public void ADisposedLogWritesNothingMore()
        {
            var lines = new List<string>();
            var game = GameOf(Tap("a", 0, 1.0));
            var log = new JudgmentLog(game, lines.Add);
            log.Dispose();

            game.Press(0, 1.0);

            Assert.That(lines, Is.Empty);
            Assert.Throws<ArgumentNullException>(() => new JudgmentLog(null));
        }
    }
}

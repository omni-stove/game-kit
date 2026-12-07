using System.Collections.Generic;
using System.Numerics;
using GameKit.Core;
using NUnit.Framework;

namespace RailShooter.Core.Tests
{
    // 同梱の tuning.json の lockOnLimit (6) を読んで確かめる。上限をコードでなくデータから読んでいることを、JSON を書き換えたら落ちることで示すため。
    public sealed class LockOnLimitTests
    {
        private const float _step = 1f / 60f;

        [Test]
        public void TheSeventhTargetUnderTheAimIsNotMarked()
        {
            var game = GameTests.NewGame(TestFiles.ShippedSpec());
            var targets = new List<Target>();
            for (var i = 1; i <= 7; i++)
            {
                targets.Add(game.AddTarget(new Vector3(0f, 0f, 10f * i), 0.5f, 100));
            }

            var hold = new InputFrame(Vector2.Zero, Vector2.Zero, true, false, false, false);
            for (var i = 0; i < 60; i++)
            {
                game.Step(hold, _step);
            }

            Assert.That(game.Marked, Has.Count.EqualTo(6));
            Assert.That(game.Marked, Is.EqualTo(targets.GetRange(0, 6)), "the nearest six are marked");
            Assert.That(targets[6].IsMarked, Is.False);
        }

        [Test]
        public void ReleasingFiresOneHomingShotPerMark()
        {
            var game = GameTests.NewGame(TestFiles.ShippedSpec());
            for (var i = 1; i <= 7; i++)
            {
                game.AddTarget(new Vector3(0f, 0f, 10f * i), 0.5f, 100);
            }

            var homing = 0;
            game.ShotFired += shot =>
            {
                if (shot.Kind == ShotKind.Homing)
                {
                    homing++;
                }
            };

            var hold = new InputFrame(Vector2.Zero, Vector2.Zero, true, false, false, false);
            for (var i = 0; i < 60; i++)
            {
                game.Step(hold, _step);
            }

            game.Step(InputFrame.None, _step);

            Assert.That(homing, Is.EqualTo(6));
        }
    }
}

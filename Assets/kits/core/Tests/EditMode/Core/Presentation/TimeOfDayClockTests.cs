using System;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class TimeOfDayClockTests
    {
        // 1 日 240 秒なので、10 秒で 1 時間進む。
        private const float _dayLength = 240f;

        private const float _tolerance = 1e-4f;

        [Test]
        public void StartsAtTheSpecStartHoursOnDayZero()
        {
            var clock = new TimeOfDayClock(new TimeOfDaySpec(_dayLength, 6f, true));

            Assert.That(clock.Hours, Is.EqualTo(6f));
            Assert.That(clock.Day, Is.EqualTo(0));
            Assert.That(clock.Paused, Is.True);
            Assert.That(clock.DayLengthSeconds, Is.EqualTo(_dayLength));
            Assert.That(clock.DayFraction, Is.EqualTo(0.25f));
        }

        [Test]
        public void SmallStepsKeepTheClockSpeedEvenLateInTheDay()
        {
            // 1 日 86400 秒を 60fps で 1 時間ぶん進める。float に丸め戻すと 16 時以降で遅れる。
            var clock = new TimeOfDayClock(86400f, 16f, false);

            for (var i = 0; i < 216000; i++)
            {
                clock.Advance(1f / 60f);
            }

            Assert.That(clock.Hours, Is.EqualTo(17f).Within(1e-2f));
        }

        [Test]
        public void TheDefaultSpecStartsAtEightAndRunsTwentyMinutesADay()
        {
            var clock = new TimeOfDayClock(TimeOfDaySpec.Default);

            Assert.That(clock.Hours, Is.EqualTo(8f));
            Assert.That(clock.DayLengthSeconds, Is.EqualTo(1200f));
            Assert.That(clock.Paused, Is.False);
        }

        [Test]
        public void AdvancingMovesTheHoursByTheDayLength()
        {
            var clock = new TimeOfDayClock(_dayLength, 6f, false);

            var passed = clock.Advance(30f);

            Assert.That(passed, Is.EqualTo(0));
            Assert.That(clock.Hours, Is.EqualTo(9f).Within(_tolerance));
            Assert.That(clock.Day, Is.EqualTo(0));
        }

        [Test]
        public void CrossingMidnightMovesToTheNextDay()
        {
            var clock = new TimeOfDayClock(_dayLength, 22f, false);

            var passed = clock.Advance(30f);

            Assert.That(passed, Is.EqualTo(1));
            Assert.That(clock.Day, Is.EqualTo(1));
            Assert.That(clock.Hours, Is.EqualTo(1f).Within(_tolerance));
        }

        [Test]
        public void ReachingMidnightExactlyIsTheStartOfTheNextDay()
        {
            var clock = new TimeOfDayClock(_dayLength, 23f, false);

            var passed = clock.Advance(10f);

            Assert.That(passed, Is.EqualTo(1));
            Assert.That(clock.Day, Is.EqualTo(1));
            Assert.That(clock.Hours, Is.EqualTo(0f));
        }

        [Test]
        public void JustBeforeMidnightStaysOnTheSameDayEvenWhenFloatRoundsToTwentyFour()
        {
            // 1 日 86400 秒なので 1 秒で 1/3600 時間進む。23.999998 から約 1.2e-6 時間進めると float では 24 に丸まる。
            var clock = new TimeOfDayClock(86400f, 23.999998f, false);

            var passed = clock.Advance(0.0043f);

            Assert.That(passed, Is.EqualTo(0));
            Assert.That(clock.Day, Is.EqualTo(0));
            Assert.That(clock.Hours, Is.LessThan(24f));
            Assert.That(clock.Hours, Is.GreaterThan(23.9999f));
        }

        [Test]
        public void ALongStepCountsEveryDayItCrosses()
        {
            var clock = new TimeOfDayClock(_dayLength, 0f, false, 4);

            var passed = clock.Advance((_dayLength * 2f) + 50f);

            Assert.That(passed, Is.EqualTo(2));
            Assert.That(clock.Day, Is.EqualTo(6));
            Assert.That(clock.Hours, Is.EqualTo(5f).Within(_tolerance));
        }

        [Test]
        public void APausedClockStaysUntilItIsResumed()
        {
            var clock = new TimeOfDayClock(new TimeOfDaySpec(_dayLength, 23f, true));

            Assert.That(clock.Advance(100f), Is.EqualTo(0));
            Assert.That(clock.Hours, Is.EqualTo(23f));
            Assert.That(clock.Day, Is.EqualTo(0));

            clock.Paused = false;

            Assert.That(clock.Advance(20f), Is.EqualTo(1));
            Assert.That(clock.Hours, Is.EqualTo(1f).Within(_tolerance));
        }

        [Test]
        public void SettingTheHoursKeepsTheDay()
        {
            var clock = new TimeOfDayClock(_dayLength, 6f, false, 3);

            clock.SetHours(26f);

            Assert.That(clock.Hours, Is.EqualTo(2f));
            Assert.That(clock.Day, Is.EqualTo(3));

            clock.SetDay(0);

            Assert.That(clock.Day, Is.EqualTo(0));
        }

        [Test]
        public void HoursWrapIntoOneDay()
        {
            Assert.That(TimeOfDayClock.Wrap(25f), Is.EqualTo(1f));
            Assert.That(TimeOfDayClock.Wrap(-1f), Is.EqualTo(23f));
            Assert.That(TimeOfDayClock.Wrap(24f), Is.EqualTo(0f));
            Assert.That(TimeOfDayClock.Wrap(-1e-9f), Is.EqualTo(0f), "a tiny negative hour rounds to 24 and wraps to 0");
        }

        [Test]
        public void ABadValueIsRejected()
        {
            var clock = new TimeOfDayClock(_dayLength, 6f, false);

            Assert.Throws<ArgumentOutOfRangeException>(() => clock.Advance(-1f));
            Assert.Throws<ArgumentOutOfRangeException>(() => clock.Advance(float.NaN));
            Assert.Throws<ArgumentOutOfRangeException>(() => clock.Advance(float.PositiveInfinity));
            Assert.Throws<ArgumentOutOfRangeException>(() => clock.SetHours(float.NaN));
            Assert.Throws<ArgumentOutOfRangeException>(() => clock.SetDay(-1));
            Assert.Throws<ArgumentOutOfRangeException>(() => new TimeOfDayClock(0f, 6f, false));
            Assert.Throws<ArgumentOutOfRangeException>(() => new TimeOfDayClock(_dayLength, 24f, false));
            Assert.Throws<ArgumentOutOfRangeException>(() => new TimeOfDayClock(_dayLength, 6f, false, -1));
            Assert.Throws<ArgumentNullException>(() => new TimeOfDayClock(null));
            Assert.That(clock.Hours, Is.EqualTo(6f), "a rejected step leaves the clock where it was");
        }
    }
}

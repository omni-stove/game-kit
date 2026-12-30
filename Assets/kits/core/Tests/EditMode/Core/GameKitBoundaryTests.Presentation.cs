using System.Linq;
using System.Reflection;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    public sealed partial class GameKitBoundaryTests
    {
        internal static readonly KitArea PresentationArea = new KitArea(
            "GameKit.Core",
            new[]
            {
                typeof(RumblePulse),
                typeof(RumbleSpec),
                typeof(RumbleJson),
                typeof(RumbleMotors),
                typeof(RumbleModel),
                typeof(RumbleLog),
                typeof(MusicCue),
                typeof(MusicMixLevels),
                typeof(MusicMixPlan),
                typeof(AreaSettler),
                typeof(MusicSeamSpec),
                typeof(MenuTransition),
                typeof(MenuTransitionKind),
                typeof(MenuFocus),
                typeof(SoundCue),
                typeof(SoundCueDirection),
                typeof(SoundCueSubtitleKind),
                typeof(SoundCueSubtitleSpec),
                typeof(SoundCueSubtitleJson),
                typeof(HealthBarSpec),
                typeof(HealthBarJson),
                typeof(DetailSpec),
                typeof(DetailJson),
                typeof(DetailStep),
                typeof(DetailLevels),
                typeof(DetailSweep),
            },
            new[]
            {
                typeof(MusicMixLevels),
                typeof(MusicMixPlan),
                typeof(AreaSettler),
                typeof(MusicSeamSpec),
                typeof(RumbleModel),
                typeof(RumbleLog),
                typeof(MenuFocus),
                typeof(HealthBarSpec),
                typeof(HealthBarJson),
                typeof(DetailSpec),
                typeof(DetailJson),
                typeof(DetailStep),
                typeof(DetailLevels),
                typeof(DetailSweep),
            });

        [Test]
        public void RumbleLogNamesNoGenreItem()
        {
            var names = typeof(RumbleLog).GetMethods(BindingFlags.Public | BindingFlags.Static).Select(m => m.Name).ToArray();

            Assert.That(names, Has.Member("Item"));
            Assert.That(names, Has.None.EqualTo("Weapon"));
        }
    }
}

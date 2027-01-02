using System;
using System.Linq;
using System.Reflection;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    public sealed partial class GameKitBoundaryTests
    {
        internal static readonly KitArea SoundArea = new KitArea(
            "GameKit.Core",
            new[]
            {
                typeof(SoundEntry),
                typeof(SoundSpec),
                typeof(SoundJson),
                typeof(SoundModel),
                typeof(SoundPlay),
                typeof(SoundOutcome),
                typeof(ISoundClips),
            },
            new[]
            {
                typeof(SoundEntry),
                typeof(SoundSpec),
                typeof(SoundJson),
                typeof(SoundModel),
                typeof(SoundPlay),
                typeof(ISoundClips),
            });

        // 入力のリプレイの結果を変えないよう、効果音はゲームの進行の乱数を受け取らず、自分の列か渡された関数だけで引く。
        [Test]
        public void TheSoundModelTakesNoGameRandom()
        {
            var parameters = typeof(SoundModel).GetConstructors(BindingFlags.Public | BindingFlags.Instance)
                .SelectMany(c => c.GetParameters())
                .Select(p => p.ParameterType)
                .Distinct()
                .ToArray();

            Assert.That(parameters, Is.EquivalentTo(new[] { typeof(SoundSpec), typeof(ulong), typeof(Func<double>) }));
        }
    }
}

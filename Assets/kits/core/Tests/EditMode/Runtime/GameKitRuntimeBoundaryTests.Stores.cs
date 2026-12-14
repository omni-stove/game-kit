using System;
using System.IO;
using System.Linq;
using NUnit.Framework;

namespace GameKit.Runtime.Tests
{
    public sealed partial class GameKitRuntimeBoundaryTests
    {
        internal static readonly Type[] StoreAndReplayTypes =
        {
            typeof(IReplayLibrary),
            typeof(ReplayLibrary),
            typeof(BlockListStore),
            typeof(BlockListLog),
            typeof(StashStore),
            typeof(PlayerNameStore),
            typeof(PlayerNameLog),
            typeof(TutorialProgressStore),
        };

        [Test]
        public void StoresAndTheReplayListTakeNoShooterType()
        {
            foreach (var type in StoreAndReplayTypes)
            {
                var signatures = type.GetConstructors().SelectMany(c => c.GetParameters()).Select(p => p.ParameterType)
                    .Concat(type.GetMethods().SelectMany(m => m.GetParameters().Select(p => p.ParameterType).Append(m.ReturnType)))
                    .Concat(type.GetProperties().Select(p => p.PropertyType));

                Assert.That(signatures.Select(t => t.Namespace ?? string.Empty), Has.None.StartsWith("Shooter"), type.Name);
            }
        }

        // 前の版のシューターキットで保存したデータを読めるよう、キーと保存先は移す前のまま
        [Test]
        public void StoresKeepTheirKeysAndPlaceFromTheShooterKit()
        {
            Assert.That(BlockListStore.DefaultKey, Is.EqualTo("Shooter.BlockList"));
            Assert.That(StashStore.LegacyDefaultKey, Is.EqualTo("Shooter.Stash"));
            Assert.That(StashStore.BrokenSuffix, Is.EqualTo(".broken"));
            Assert.That(PlayerNameStore.DefaultKey, Is.EqualTo("Shooter.PlayerName"));
            Assert.That(TutorialProgressStore.DefaultKey, Is.EqualTo("Shooter.TutorialCompleted"));
            Assert.That(Path.GetFileName(ReplayLibrary.DefaultDirectory), Is.EqualTo("Replays"));
            Assert.That(BlockListLog.Tag, Is.EqualTo("[Block]"));
            Assert.That(PlayerNameLog.Tag, Is.EqualTo("[Name]"));
        }

        // 持ち物庫はジャンルに関わらず使うので、新しく保存するキーにジャンルの名前を入れない
        [Test]
        public void TheStashSavesUnderAKeyWithoutAGenreName()
        {
            Assert.That(StashStore.DefaultKey, Is.EqualTo("GameKit.Stash"));
            Assert.That(new StashStore().Key, Does.Not.StartWith("Shooter"));
            Assert.That(new StashStore().LegacyKey, Is.EqualTo(StashStore.LegacyDefaultKey));
        }
    }
}

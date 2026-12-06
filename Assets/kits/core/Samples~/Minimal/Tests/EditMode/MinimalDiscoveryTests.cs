using System.Collections.Generic;
using System.Linq;
using GameKit.Core;
using NUnit.Framework;
using Vector3 = System.Numerics.Vector3;

namespace GameKit.Samples.Minimal.Tests
{
    public sealed class MinimalDiscoveryTests
    {
        public const string StartId = "minimal.travel.start";
        public const string WestId = "minimal.travel.west";
        public const string EastId = "minimal.travel.east";

        private static readonly Vector3 _west = new Vector3(-8f, 0.05f, 7f);

        private StringTable _en;
        private StringTable _ja;

        [SetUp]
        public void SetUp()
        {
            _en = MinimalTestData.Table(GameLanguage.English);
            _ja = MinimalTestData.Table(GameLanguage.Japanese);
        }

        [Test]
        public void TheSampleDataCoversTheFloorAndNamesEveryTarget()
        {
            var spec = MinimalGearTests.SampleSpec();
            var codex = Codex();
            var map = MinimalData.ReadMapReveal(MinimalTestData.Text(MinimalResources.MapRevealPath), MinimalResources.MapRevealPath);
            var travel = FastTravel();

            Assert.That(codex.Stages, Is.EqualTo(new[] { "seen", "broken" }));
            Assert.That(spec.TargetCodexIds, Is.EqualTo(codex.Entries.Select(e => e.Id)), "one codex entry for each target, in the same order");
            Assert.That(map.CellCount, Is.EqualTo(100));
            Assert.That(map.OriginX, Is.EqualTo(-spec.FloorHalfExtents.X), "the grid starts at the floor's edge");
            Assert.That(map.Columns * map.CellSize, Is.EqualTo(spec.FloorHalfExtents.X * 2f));
            Assert.That(map.Rows * map.CellSize, Is.EqualTo(spec.FloorHalfExtents.Z * 2f));
            Assert.That(travel.Points.Select(p => p.Id), Is.EqualTo(new[] { StartId, WestId, EastId }));
            Assert.That(travel.Find(StartId).Position, Is.EqualTo(spec.PlayerSpawn));
            Assert.That(travel.Points.Where(p => p.DiscoveredAtStart).Select(p => p.Id), Is.EqualTo(new[] { StartId }));
            foreach (var point in travel.Points)
            {
                Assert.That(System.Math.Abs(point.Position.X), Is.LessThan(spec.FloorHalfExtents.X), point.Id + " stands on the floor");
                Assert.That(System.Math.Abs(point.Position.Z), Is.LessThan(spec.FloorHalfExtents.Z), point.Id + " stands on the floor");
                Assert.That(point.Position.Y, Is.GreaterThan(spec.KillHeight));
            }

            var keys = codex.Entries.Select(e => e.DisplayNameKey).Concat(travel.Points.Select(p => p.NameKey)).ToArray();
            Assert.That(keys, Has.None.Empty);
            foreach (var key in keys)
            {
                Assert.That(_en.Contains(key), Is.True, "en: " + key);
                Assert.That(_ja.Contains(key), Is.True, "ja: " + key);
            }
        }

        [Test]
        public void HittingATargetPutsItInTheCodexAndBreakingItCompletesIt()
        {
            var discovery = Sample(new MemoryStorage());
            var game = new MinimalGame(MinimalGearTests.SampleSpec(), MinimalGearTests.SampleFactions(), MinimalGearTests.SampleContent());
            var left = game.Targets[0];

            Assert.That(MinimalHud.CodexLine(_en, discovery), Is.EqualTo("Codex 0% (0 / 5)"));

            var seen = discovery.SeeTarget(left);
            Assert.That(seen, Has.Count.EqualTo(1));
            Assert.That(seen[0].IsFirst, Is.True);
            Assert.That(seen[0].Completed, Is.False);
            Assert.That(MinimalLog.Codex(seen[0], discovery.CodexCompleted, discovery.CodexTotal), Is.EqualTo("[Codex] minimal.target.left: new -> seen; 0/5 complete"));

            var broken = discovery.BreakTarget(left);
            Assert.That(broken.Single().Completed, Is.True);
            Assert.That(discovery.CodexCompleted, Is.EqualTo(1));
            Assert.That(MinimalLog.Codex(broken[0], discovery.CodexCompleted, discovery.CodexTotal), Is.EqualTo("[Codex] minimal.target.left: seen -> broken (complete); 1/5 complete"));
            Assert.That(MinimalHud.CodexLine(_en, discovery), Is.EqualTo("Codex 20% (1 / 5)"));
            Assert.That(MinimalHud.CodexLine(_ja, discovery), Is.EqualTo("図鑑 20% (1 / 5)"));

            Assert.That(discovery.SeeTarget(left), Is.Empty, "hitting it again does not lower the stage");
        }

        [Test]
        public void TheFriendlyTargetIsCompleteOnceSeen()
        {
            var discovery = Sample(new MemoryStorage());
            var game = new MinimalGame(MinimalGearTests.SampleSpec(), MinimalGearTests.SampleFactions(), MinimalGearTests.SampleContent());
            var ally = game.Targets[1];

            Assert.That(ally.CodexId, Is.EqualTo("minimal.target.ally"));
            Assert.That(ally.IsHostile, Is.False);
            Assert.That(discovery.SeeTarget(ally).Single().Completed, Is.True, "the friendly target cannot be broken, so seeing it completes it");
            Assert.That(discovery.CodexFraction, Is.EqualTo(0.2f));
        }

        [Test]
        public void WalkingRevealsTheMapAroundThePlayer()
        {
            var discovery = Sample(new MemoryStorage());
            var found = new List<FastTravelPoint>();

            Assert.That(MinimalHud.ExploredLine(_en, discovery), Is.EqualTo("Explored 0%"));

            var revealed = discovery.Walk(MinimalSpec.DefaultPlayerSpawn, found);

            Assert.That(revealed, Is.EqualTo(4), "the four cells whose centers are within 2.5 of (0, -6)");
            Assert.That(found, Is.Empty, "the start point is open from the beginning");
            Assert.That(MinimalLog.Explore(revealed, discovery.Map), Is.EqualTo("[Explore] +4 cells; 4/100 explored (4%)"));
            Assert.That(MinimalHud.ExploredLine(_en, discovery), Is.EqualTo("Explored 4%"));
            Assert.That(MinimalHud.ExploredLine(_ja, discovery), Is.EqualTo("探索済み 4%"));
            Assert.That(discovery.Walk(MinimalSpec.DefaultPlayerSpawn, found), Is.Zero, "standing still reveals nothing new");
        }

        [Test]
        public void WalkingToATravelPointFindsItAndItCanBeChosen()
        {
            var discovery = Sample(new MemoryStorage());
            var found = new List<FastTravelPoint>();

            Assert.That(discovery.Destination.Id, Is.EqualTo(StartId));
            Assert.That(MinimalHud.TravelLine(_en, discovery, "T", "G"), Is.EqualTo("Travel to Start (T to choose · G to go)"));
            Assert.That(discovery.SelectNextDestination().Id, Is.EqualTo(StartId), "only the start is found yet");

            discovery.Walk(_west, found);

            Assert.That(found.Select(p => p.Id), Is.EqualTo(new[] { WestId }));
            Assert.That(MinimalLog.Discovered(found[0]), Does.StartWith("[FastTravel] discovered minimal.travel.west ("));
            Assert.That(discovery.SelectNextDestination().Id, Is.EqualTo(WestId));
            Assert.That(MinimalHud.TravelLine(_ja, discovery, "T", "G"), Is.EqualTo("移動先 西の角 (T で選ぶ ・ G で飛ぶ)"));
            Assert.That(discovery.SelectNextDestination().Id, Is.EqualTo(StartId), "choosing goes round the found points");
        }

        [Test]
        public void TravelingMovesThePlayerOnlyDuringTheRound()
        {
            var discovery = Sample(new MemoryStorage());
            var game = new MinimalGame(MinimalGearTests.SampleSpec(), MinimalGearTests.SampleFactions(), MinimalGearTests.SampleContent());
            discovery.Walk(_west, new List<FastTravelPoint>());
            discovery.SelectNextDestination();

            Assert.That(discovery.TravelTo(game, out _, out var blocker), Is.EqualTo(FastTravelRefusal.Blocked));
            Assert.That(blocker, Is.EqualTo(MinimalDiscovery.RoundBlocker));
            Assert.That(MinimalLog.TravelRefused(FastTravelRefusal.Blocked, WestId, blocker), Is.EqualTo("[FastTravel] refused minimal.travel.west: Blocked (round)"));
            Assert.That(game.PlayerPosition, Is.EqualTo(MinimalSpec.DefaultPlayerSpawn));

            game.Start();
            Assert.That(discovery.TravelTo(game, out var destination, out blocker), Is.EqualTo(FastTravelRefusal.None));

            Assert.That(destination.Id, Is.EqualTo(WestId));
            Assert.That(blocker, Is.Null);
            Assert.That(game.PlayerPosition, Is.EqualTo(_west));
            Assert.That(game.Facing.X, Is.EqualTo(1f).Within(1e-5f), "the point faces +X (90 degrees)");
            Assert.That(MinimalLog.Traveled(destination), Does.StartWith("[FastTravel] traveled to minimal.travel.west ("));
        }

        [Test]
        public void WithNothingFoundThereIsNoDestination()
        {
            var discovery = new MinimalDiscovery(CodexSpec.Default, MapRevealSpec.Default, FastTravelSpec.Default, new MemoryStorage());
            var game = new MinimalGame(MinimalSpec.Default);
            game.Start();

            Assert.That(discovery.Destination, Is.Null);
            Assert.That(discovery.SelectNextDestination(), Is.Null);
            Assert.That(discovery.TravelTo(game, out var destination, out _), Is.EqualTo(FastTravelRefusal.UnknownDestination));
            Assert.That(destination, Is.Null);
            Assert.That(MinimalHud.TravelLine(_en, discovery, "T", "G"), Is.EqualTo("No travel point found yet"));
            Assert.That(MinimalHud.CodexLine(_en, discovery), Is.EqualTo("Codex 0% (0 / 0)"));
            Assert.That(MinimalTextKeys.TravelNoticeKey(FastTravelRefusal.UnknownDestination), Is.EqualTo(MinimalTextKeys.NoticeTravelNone));
            Assert.That(MinimalTextKeys.TravelNoticeKey(FastTravelRefusal.Blocked), Is.EqualTo(MinimalTextKeys.NoticeTravelBlocked));
            Assert.That(MinimalTextKeys.TravelNoticeKey(FastTravelRefusal.None), Is.EqualTo(MinimalTextKeys.NoticeTraveled));
        }

        [Test]
        public void TheCodexTheMapAndTheFoundPointsAreKeptForTheNextStart()
        {
            var storage = new MemoryStorage();
            var discovery = Sample(storage);
            var game = new MinimalGame(MinimalGearTests.SampleSpec(), MinimalGearTests.SampleFactions(), MinimalGearTests.SampleContent());
            discovery.BreakTarget(game.Targets[0]);
            discovery.Walk(MinimalSpec.DefaultPlayerSpawn, new List<FastTravelPoint>());
            discovery.Walk(_west, new List<FastTravelPoint>());
            discovery.Save();

            Assert.That(storage.Slots.Keys, Is.EquivalentTo(new[] { MinimalDiscovery.CodexSlot, MinimalDiscovery.MapRevealSlot, MinimalDiscovery.FastTravelSlot }));
            Assert.That(MinimalBootstrap.Syncs(MinimalDiscovery.CodexSlot), Is.False, "kept on the device, not sent to the cloud");

            var restarted = Sample(storage);
            restarted.Load();

            Assert.That(restarted.Record, Is.EqualTo(discovery.Record));
            Assert.That(restarted.CodexCompleted, Is.EqualTo(1));
            Assert.That(restarted.Map.RevealedCount, Is.EqualTo(discovery.Map.RevealedCount));
            Assert.That(restarted.Map.RevealedCount, Is.GreaterThan(4));
            Assert.That(restarted.Travel.IsDiscovered(WestId), Is.True);
            Assert.That(restarted.Travel.IsDiscovered(EastId), Is.False);
        }

        [Test]
        public void BrokenSavesStartFromNothingAndWarn()
        {
            var storage = new MemoryStorage();
            storage.Write(MinimalDiscovery.CodexSlot, "{ not json");
            storage.Write(MinimalDiscovery.MapRevealSlot, "not base64!");
            storage.Write(MinimalDiscovery.FastTravelSlot, "[]");
            var warnings = new List<string>();
            var discovery = new MinimalDiscovery(Codex(), MapRevealSpec.Default, FastTravel(), storage, warnings.Add);

            discovery.Load();

            Assert.That(discovery.Record, Is.EqualTo(CodexRecord.Empty));
            Assert.That(discovery.Map.RevealedCount, Is.Zero);
            Assert.That(discovery.Travel.Discovered.Select(p => p.Id), Is.EqualTo(new[] { StartId }));
            Assert.That(warnings, Has.Count.EqualTo(3));
            Assert.That(warnings[0], Does.StartWith("save slot 'minimal-codex' could not be read"));
            Assert.That(warnings[1], Does.StartWith("save slot 'minimal-map-reveal' could not be read"));
            Assert.That(warnings[2], Does.StartWith("save slot 'minimal-fast-travel' could not be read"));
        }

        [Test]
        public void AMapSavedForAnotherGridIsNotRead()
        {
            var storage = new MemoryStorage();
            var other = new MapReveal(new MapRevealSpec(columns: 4, rows: 4));
            other.Reveal(Vector3.Zero);
            storage.Write(MinimalDiscovery.MapRevealSlot, other.ToBase64());
            var warnings = new List<string>();
            var discovery = new MinimalDiscovery(Codex(), Map(), FastTravel(), storage, warnings.Add);

            discovery.Load();

            Assert.That(discovery.Map.RevealedCount, Is.Zero);
            Assert.That(warnings.Single(), Does.Contain("4x4"));
        }

        // README の Minimal の手順が名指しするログの印・保存の枠・フォルダー・データが、サンプルに実在するかだけを見る。
        [Test]
        public void TheSampleStepsInTheReadmeNameWhatExists()
        {
            string readme = null;
            for (var directory = new System.IO.DirectoryInfo(System.IO.Directory.GetCurrentDirectory()); directory != null; directory = directory.Parent)
            {
                var path = System.IO.Path.Combine(directory.FullName, "Assets", "kits", "core", "README.md");
                if (System.IO.File.Exists(path))
                {
                    readme = System.IO.File.ReadAllText(path);
                    break;
                }
            }

            if (readme == null)
            {
                Assert.Ignore("Assets/kits/core/README.md exists only in the game-kit repository");
            }

            foreach (var tag in new[] { MinimalLog.EquipmentTag, MinimalLog.CraftTag, MinimalLog.CodexTag, MinimalLog.ExploreTag, MinimalLog.FastTravelTag })
            {
                Assert.That(readme, Does.Contain("`" + tag + "`"), tag);
            }

            foreach (var slot in new[] { MinimalDiscovery.CodexSlot, MinimalDiscovery.MapRevealSlot, MinimalDiscovery.FastTravelSlot })
            {
                Assert.That(readme, Does.Contain("`" + slot + GameKit.Runtime.FileSaveStorage.FileExtension + "`"), slot);
            }

            Assert.That(readme, Does.Contain("`" + MinimalBootstrap.SaveFolderName + "`"));
            Assert.That(readme, Does.Contain("`" + MinimalResources.FastTravelPath.Substring(MinimalResources.Root.Length + 1) + ".json`"));

            Assert.That(readme, Does.Contain("`" + GameKit.Runtime.CameraRig.LogTag + "`"));
            Assert.That(readme, Does.Contain("`" + GameKit.Runtime.ScreenEffects.LogTag + "`"));
            foreach (var path in new[] { MinimalResources.CameraFollowPath, MinimalResources.CameraFeelPath, MinimalResources.ScreenEffectsPath, MinimalResources.TuningPath })
            {
                Assert.That(readme, Does.Contain("`" + path.Substring(MinimalResources.Root.Length + 1) + ".json`"), path);
            }

            Assert.That(readme, Does.Contain("`" + MinimalSpecJson.HitCameraPunchItem + "`"));
        }

        private static MinimalDiscovery Sample(ISaveStorage storage)
        {
            return new MinimalDiscovery(Codex(), Map(), FastTravel(), storage);
        }

        private static CodexSpec Codex()
        {
            return MinimalData.ReadCodex(MinimalTestData.Text(MinimalResources.CodexPath), MinimalResources.CodexPath);
        }

        private static MapRevealSpec Map()
        {
            return MinimalData.ReadMapReveal(MinimalTestData.Text(MinimalResources.MapRevealPath), MinimalResources.MapRevealPath);
        }

        private static FastTravelSpec FastTravel()
        {
            return MinimalData.ReadFastTravel(MinimalTestData.Text(MinimalResources.FastTravelPath), MinimalResources.FastTravelPath);
        }
    }
}

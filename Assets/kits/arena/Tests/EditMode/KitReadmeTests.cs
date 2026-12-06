using System.IO;
using Arena.Core;
using Arena.Core.Net;
using Arena.Editor;
using Arena.Runtime;
using GameKit.Runtime;
using NUnit.Framework;
using UnityEngine;

namespace Arena.Tests
{
    // README の手順が指すもの (メニュー・引数・ファイル・型と項目・セーブの名前) があるかだけを確かめる。
    public sealed class KitReadmeTests
    {
        // このリポジトリではキットが Assets の下にあり、パッケージとして入れたプロジェクトでは Packages の下にあるので、両方を探す。
        private const string _repositoryKit = "Assets/kits/arena";

        [Test]
        public void TheReadmeNamesTheSceneBuilder()
        {
            var readme = ReadReadme();

            Assert.That(readme, Does.Contain("`" + SceneBuilder.MenuPath.Replace("/", " > ") + "`"));
            Assert.That(readme, Does.Contain("-executeMethod " + typeof(SceneBuilder).FullName + "." + nameof(SceneBuilder.Build)));
            Assert.That(readme, Does.Contain("`" + SceneBuilder.ScenePathArgument + " "));
            Assert.That(readme, Does.Contain("`" + SceneBuilder.LoadoutName + "`"));
        }

        [Test]
        public void TheReadmeNamesTheKeysOfTheLoadoutScreenAndTheMatch()
        {
            var readme = ReadReadme();
            var screen = new GameObject("ArenaReadmeTest").AddComponent<LoadoutScreen>();
            try
            {
                var serialized = new UnityEditor.SerializedObject(screen);
                Assert.That(serialized.FindProperty("_previousSlotKey").intValue, Is.EqualTo((int)KeyCode.UpArrow));
                Assert.That(serialized.FindProperty("_nextSlotKey").intValue, Is.EqualTo((int)KeyCode.DownArrow));
                Assert.That(serialized.FindProperty("_previousPartKey").intValue, Is.EqualTo((int)KeyCode.LeftArrow));
                Assert.That(serialized.FindProperty("_nextPartKey").intValue, Is.EqualTo((int)KeyCode.RightArrow));
                Assert.That(serialized.FindProperty("_confirmKey").intValue, Is.EqualTo((int)KeyCode.Return));
                Assert.That(serialized.FindProperty("_revertKey").intValue, Is.EqualTo((int)KeyCode.Escape));
            }
            finally
            {
                Object.DestroyImmediate(screen.gameObject);
            }

            Assert.That(readme, Does.Contain("上下の矢印キー"));
            Assert.That(readme, Does.Contain("左右の矢印キー"));
            Assert.That(readme, Does.Contain("Enter で決める"));
            Assert.That(readme, Does.Contain("Esc"));
            Assert.That(readme, Does.Contain("Enter (Start) で組み替え画面に戻る"));
        }

        [Test]
        public void TheReadmeNamesTheKitJsonThatExists()
        {
            var readme = ReadReadme();

            Assert.That(readme, Does.Contain("`Resources/" + ResourcePaths.Folder + "/`"));
            foreach (var path in new[]
            {
                ResourcePaths.PartsPath, ResourcePaths.RobotsPath, ResourcePaths.StagesPath, ResourcePaths.BehaviorsPath,
                ResourcePaths.StarterPath, ResourcePaths.TournamentPath, ResourcePaths.TuningPath,
            })
            {
                Assert.That(Resources.Load<TextAsset>(path), Is.Not.Null, path);
                Assert.That(readme, Does.Contain("`" + Path.GetFileName(path) + ".json`"), path);
            }

            Assert.That(readme, Does.Contain("`" + TournamentJson.RoundsItem + "`"));
            Assert.That(readme, Does.Contain("`" + TournamentJson.RobotIdItem + "`"));
            Assert.That(readme, Does.Contain("`" + TournamentJson.StageIdItem + "`"));
            Assert.That(readme, Does.Contain("`" + TournamentJson.RewardPartIdItem + "`"));
            Assert.That(readme, Does.Contain("`" + OwnedPartsJson.PartsItem + "`"));
            Assert.That(readme, Does.Contain("`" + OwnedPartsJson.LoadoutItem + "`"));
        }

        [Test]
        public void TheReadmeNamesTheSavesThatArenaWrites()
        {
            var readme = ReadReadme();

            Assert.That(readme, Does.Contain("`" + FileSaveStorage.DefaultDirectoryName + "`"));
            Assert.That(readme, Does.Contain("`" + OwnedPartsJson.DefaultSlot + "`"));
            Assert.That(readme, Does.Contain("`" + TournamentJson.DefaultSlot + "`"));
        }

        [Test]
        public void TheReadmeNamesTheMembersThatExist()
        {
            var readme = ReadReadme();

            Assert.That(readme, Does.Contain("`" + nameof(IOpponentDriver) + "`"));
            Assert.That(readme, Does.Contain("`" + nameof(Bootstrap) + "." + nameof(Bootstrap.Opponent) + "`"));
            Assert.That(readme, Does.Contain("`" + nameof(Bootstrap) + "." + nameof(Bootstrap.RoundDecided) + "`"));
            Assert.That(readme, Does.Contain("`" + nameof(TournamentResult.MessageKey) + "`"));
            Assert.That(readme, Does.Contain("`" + nameof(ArenaSignals) + "." + nameof(ArenaSignals.Loadout) + "`"));
            Assert.That(readme, Does.Contain("`" + nameof(ArenaSignals) + "." + nameof(ArenaSignals.LocalRobot) + "`"));
            Assert.That(readme, Does.Contain("`new " + nameof(Career) + "("));
            Assert.That(readme, Does.Contain("`" + nameof(Career.OpenLoadout) + "`"));
            Assert.That(readme, Does.Contain("`" + nameof(Career.Equip) + "("));
            Assert.That(readme, Does.Contain("`" + nameof(Career.StartRound) + "("));
            Assert.That(readme, Does.Contain("`" + nameof(Career.Finish) + "`"));
            Assert.That(readme, Does.Contain("`" + nameof(TournamentJson) + "." + nameof(TournamentJson.SaveResult) + "("));
        }

        [Test]
        public void TheReadmeNamesTheOnlineArgumentsAndMembers()
        {
            var readme = ReadReadme();

            Assert.That(readme, Does.Contain("`" + NetRequest.HostArgument + "`"));
            Assert.That(readme, Does.Contain("`" + NetRequest.JoinArgument + " "));
            Assert.That(readme, Does.Contain("`" + NetRequest.PortArgument + " "));
            Assert.That(readme, Does.Contain(NetSettings.DefaultPort.ToString(System.Globalization.CultureInfo.InvariantCulture)));
            Assert.That(readme, Does.Contain("`" + nameof(Bootstrap) + "." + nameof(Bootstrap.StartOnline) + "(" + nameof(NetRequest) + "." + nameof(NetRequest.Host) + "("));
            Assert.That(readme, Does.Contain("`" + nameof(Bootstrap) + "." + nameof(Bootstrap.StartOnline) + "(" + nameof(NetRequest) + "." + nameof(NetRequest.Join) + "("));
            Assert.That(readme, Does.Contain("`" + nameof(Bootstrap) + "." + nameof(Bootstrap.OnlineRequest) + "`"));
            Assert.That(readme, Does.Contain("`" + nameof(Bootstrap) + "." + nameof(Bootstrap.OnlineDecided) + "`"));
            Assert.That(readme, Does.Contain("`" + nameof(Bootstrap) + "." + nameof(Bootstrap.OnlineClosed) + "`"));
            Assert.That(readme, Does.Contain("`" + nameof(NetReasons) + "`"));
            Assert.That(readme, Does.Contain("`new " + nameof(HostSession) + "("));
            Assert.That(readme, Does.Contain("`new " + nameof(GuestSession) + "("));
            Assert.That(readme, Does.Contain("`" + nameof(HostSession.Open) + "("));
            Assert.That(readme, Does.Contain("`" + nameof(GuestSession.Join) + "("));
            Assert.That(readme, Does.Contain("`" + nameof(GuestSession.View) + "`"));
            Assert.That(readme, Does.Contain("`new " + nameof(GameKit.Net.UdpMatchTransport) + "(" + nameof(NetSettings) + "." + nameof(NetSettings.TransportOptions) + "())`"));
        }

        [Test]
        public void TheReadmeInstallsTheVersionsOfThePackages()
        {
            var readme = ReadReadme();
            var package = File.ReadAllText(Path.Combine(KitFolder(), "package.json"));

            Assert.That(package, Does.Contain("\"version\": \"0.1.0\""));
            Assert.That(package, Does.Contain("\"com.omnistove.game-kit\": \"0.2.0\""));
            Assert.That(readme, Does.Contain("path=/Assets/kits/core#v0.2.0"));
            Assert.That(readme, Does.Contain("path=/Assets/kits/arena#v0.1.0"));
        }

        private static string KitFolder()
        {
            var package = UnityEditor.PackageManager.PackageInfo.FindForAssembly(typeof(SceneBuilder).Assembly);
            return package != null ? package.resolvedPath : _repositoryKit;
        }

        private static string ReadReadme()
        {
            var path = Path.Combine(KitFolder(), "README.md");
            if (!File.Exists(path))
            {
                Assert.Ignore("the Arena Robot Battle Kit README is not at " + path);
            }

            return File.ReadAllText(path);
        }
    }
}

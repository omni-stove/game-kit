using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    public sealed class KitLayoutTests
    {
        private const string _coreKit = "core";
        private const string _corePackage = "com.omnistove.game-kit";
        private const string _topDownKit = "topdown";
        private const string _shmupKit = "shmup";
        private const string _platformerKit = "platformer";
        private const string _rtsKit = "rts";
        private const string _action3DKit = "action3d";
        private const string _brawlerKit = "brawler";
        private const string _railShooterKit = "railshooter";
        private const string _rhythmKit = "rhythm";
        private const string _effekseerKit = "effekseer";
        private const string _engineFreeSuffix = ".Core";

        // ジャンルを持たず、外のパッケージを core の口につなぐだけのキット。遊びの芯が無いので、エンジンに依らない .Core を求めない。
        private static readonly string[] _adapterKits = { _effekseerKit };

        // 決まりはどのキットにも同じに当てるが、キットのフォルダが消えても黙って通らないよう、今あるジャンルのキットを名前で挙げる。
        private static readonly string[] _genreKits = { _action3DKit, "adv", _brawlerKit, _platformerKit, _railShooterKit, _rhythmKit, "rpg", _rtsKit, _shmupKit, "shooter", "tactics", _topDownKit };

        [Test]
        public void TheGenreKitsAreAllChecked()
        {
            var names = KitFolders().Select(Path.GetFileName).ToArray();

            foreach (var kit in _genreKits)
            {
                Assert.That(names, Does.Contain(kit));
            }
        }

        [Test]
        public void TheArenaGameIsACoreSampleNotAKit()
        {
            var folders = KitFolders();
            var core = folders.First(kit => Path.GetFileName(kit) == _coreKit);
            var samples = Member(Package(core), "samples").Elements;
            var arena = samples.FirstOrDefault(sample => Member(sample, "displayName")?.Text == "Arena");

            Assert.That(folders.Select(Path.GetFileName), Does.Not.Contain("arena"));
            Assert.That(arena, Is.Not.Null, "the core package lists the Arena sample");
            Assert.That(Member(arena, "path").Text, Is.EqualTo("Samples~/Arena"));
            foreach (var folder in new[] { "Scripts/Core", "Scripts/Runtime", "Scripts/Editor", "Resources/GameKitArena", "Tests/EditMode" })
            {
                Assert.That(Directory.Exists(Path.Combine(core, "Samples~", "Arena", folder)), Is.True, folder);
            }
        }

        [Test]
        public void EveryGenreKitHasAnEngineFreeCoreAssembly()
        {
            foreach (var kit in KitFolders().Where(kit => Path.GetFileName(kit) != _coreKit && !_adapterKits.Contains(Path.GetFileName(kit))))
            {
                var engineFree = Asmdefs(kit)
                    .Where(asmdef => !asmdef.Key.Contains("Samples~", StringComparison.Ordinal))
                    .Where(asmdef => Member(asmdef.Value, "name").Text.EndsWith(_engineFreeSuffix, StringComparison.Ordinal))
                    .Where(asmdef => Member(asmdef.Value, "noEngineReferences")?.Kind == JsonNodeKind.True)
                    .Select(asmdef => Member(asmdef.Value, "name").Text)
                    .ToArray();
                Assert.That(engineFree, Is.Not.Empty, kit + " has no *" + _engineFreeSuffix + " assembly with noEngineReferences");
            }
        }

        [Test]
        public void TheAdapterKitsAreAllChecked()
        {
            var names = KitFolders().Select(Path.GetFileName).ToArray();

            foreach (var kit in _adapterKits)
            {
                Assert.That(names, Does.Contain(kit));
            }
        }

        // 外のパッケージが入っていないプロジェクトでも、キットを入れただけでコンパイルが通るよう、アダプタのキットの asmdef はどれもそのパッケージの define が無ければ外れるようにする。
        [Test]
        public void EveryAdapterKitAssemblyBuildsOnlyWithItsPackage()
        {
            foreach (var kit in KitFolders().Where(kit => _adapterKits.Contains(Path.GetFileName(kit))))
            {
                var asmdefs = Asmdefs(kit).ToArray();
                Assert.That(asmdefs, Is.Not.Empty, kit);
                foreach (var asmdef in asmdefs)
                {
                    var constraints = (Member(asmdef.Value, "defineConstraints")?.Elements ?? new List<JsonNode>()).Select(node => node.Text).ToArray();
                    var defines = (Member(asmdef.Value, "versionDefines")?.Elements ?? new List<JsonNode>()).Select(node => Member(node, "define")?.Text).ToArray();

                    Assert.That(defines, Is.Not.Empty, asmdef.Key);
                    Assert.That(constraints.Intersect(defines), Is.Not.Empty, asmdef.Key);
                }
            }
        }

        [TestCase(_effekseerKit)]
        public void TheAdapterKitDependsOnTheCoreKitAlone(string name)
        {
            var kit = KitFolders().First(folder => Path.GetFileName(folder) == name);
            var dependencies = Member(Package(kit), "dependencies").Members.Select(member => member.Key).ToArray();

            Assert.That(dependencies, Is.EqualTo(new[] { _corePackage }));
        }

        [TestCase(_topDownKit)]
        [TestCase(_shmupKit)]
        [TestCase(_platformerKit)]
        [TestCase(_rtsKit)]
        [TestCase(_action3DKit)]
        [TestCase(_brawlerKit)]
        [TestCase(_railShooterKit)]
        [TestCase(_rhythmKit)]
        [TestCase("adv")]
        [TestCase("rpg")]
        public void TheKitDependsOnTheCoreKitAlone(string name)
        {
            var kit = KitFolders().First(folder => Path.GetFileName(folder) == name);
            var dependencies = Member(Package(kit), "dependencies").Members.Select(member => member.Key).ToArray();

            Assert.That(dependencies, Is.EqualTo(new[] { _corePackage }));
        }

        [TestCase(_topDownKit, "TopDown")]
        [TestCase(_shmupKit, "Shmup")]
        [TestCase(_platformerKit, "Platformer")]
        [TestCase(_rtsKit, "Rts")]
        [TestCase(_action3DKit, "Action3D")]
        [TestCase(_brawlerKit, "Brawler")]
        [TestCase(_railShooterKit, "RailShooter")]
        [TestCase(_rhythmKit, "Rhythm")]
        [TestCase("adv", "Adv")]
        [TestCase("rpg", "Rpg")]
        public void TheKitAssembliesAreTheEngineFreeCoreAndTheRuntime(string name, string prefix)
        {
            var kit = KitFolders().First(folder => Path.GetFileName(folder) == name);
            var assemblies = Asmdefs(kit).ToDictionary(asmdef => Member(asmdef.Value, "name").Text, asmdef => asmdef.Value);

            Assert.That(assemblies.Keys, Does.Contain(prefix + ".Core"));
            Assert.That(assemblies.Keys, Does.Contain(prefix + ".Runtime"));
            Assert.That(Member(assemblies[prefix + ".Core"], "noEngineReferences")?.Kind, Is.EqualTo(JsonNodeKind.True));
            Assert.That(Member(assemblies[prefix + ".Runtime"], "noEngineReferences")?.Kind, Is.EqualTo(JsonNodeKind.False));
        }

        // 表は型・項目・ファイルの写しになり、コードを変えるたびに README も直すことになるので、README は手順だけにする。
        [Test]
        public void NoKitReadmeHasATable()
        {
            foreach (var kit in KitFolders())
            {
                var readme = Path.Combine(kit, "README.md");

                Assert.That(File.Exists(readme), Is.True, readme);
                Assert.That(File.ReadAllLines(readme).Where(line => line.TrimStart().StartsWith('|')), Is.Empty, readme);
            }
        }

        [Test]
        public void EveryKitFolderIsAPackageNamedAfterIt()
        {
            foreach (var kit in KitFolders())
            {
                var expected = Path.GetFileName(kit) == _coreKit ? _corePackage : _corePackage + "." + Path.GetFileName(kit);
                Assert.That(Member(Package(kit), "name")?.Text, Is.EqualTo(expected), kit);
            }
        }

        [Test]
        public void EveryGenreKitDependsOnTheCoreKitAndTheCoreKitOnNoGenre()
        {
            foreach (var kit in KitFolders())
            {
                var dependencies = (Member(Package(kit), "dependencies")?.Members ?? new List<KeyValuePair<string, JsonNode>>())
                    .Select(member => member.Key)
                    .ToArray();
                if (Path.GetFileName(kit) == _coreKit)
                {
                    Assert.That(dependencies.Where(name => name.StartsWith(_corePackage, StringComparison.Ordinal)), Is.Empty, kit);
                }
                else
                {
                    Assert.That(dependencies, Does.Contain(_corePackage), kit);
                }
            }
        }

        // 版を上げた core を、古い版を求めるキットと一緒に入れて食い違わせないよう、どのキットも今の core の版を求める。
        [Test]
        public void EveryGenreKitDependsOnTheCurrentVersionOfTheCoreKit()
        {
            var folders = KitFolders();
            var coreVersion = Member(Package(folders.First(kit => Path.GetFileName(kit) == _coreKit)), "version")?.Text;

            Assert.That(coreVersion, Is.EqualTo("0.2.0"));
            foreach (var kit in folders.Where(kit => Path.GetFileName(kit) != _coreKit))
            {
                var dependencies = Member(Package(kit), "dependencies");
                Assert.That(Member(dependencies, _corePackage)?.Text, Is.EqualTo(coreVersion), kit);
            }
        }

        [Test]
        public void TheShooterKitIsAtTheVersionThatUsesTheCoreParts()
        {
            var kit = KitFolders().First(folder => Path.GetFileName(folder) == "shooter");

            Assert.That(Member(Package(kit), "version")?.Text, Is.EqualTo("0.2.0"));
        }

        [Test]
        public void KitAssembliesReferenceOnlyTheirOwnKitAndTheCoreKit()
        {
            var kits = KitFolders();
            var owners = new Dictionary<string, string>();
            foreach (var kit in kits)
            {
                foreach (var asmdef in Asmdefs(kit))
                {
                    owners[Member(asmdef.Value, "name").Text] = Path.GetFileName(kit);
                }
            }

            foreach (var kit in kits)
            {
                var own = Path.GetFileName(kit);
                foreach (var asmdef in Asmdefs(kit))
                {
                    var references = Member(asmdef.Value, "references")?.Elements ?? new List<JsonNode>();
                    foreach (var reference in references)
                    {
                        if (!owners.TryGetValue(reference.Text, out var owner))
                        {
                            continue;
                        }

                        Assert.That(owner == own || owner == _coreKit, Is.True, asmdef.Key + " references " + reference.Text + " of the " + owner + " kit");
                    }
                }
            }
        }

        [Test]
        public void CoreReadmeNamesNoKitType()
        {
            var readme = Path.Combine(KitFolders().First(kit => Path.GetFileName(kit) == _coreKit), "README.md");
            Assert.That(File.Exists(readme), Is.True, readme);
            var text = File.ReadAllText(readme);
            var named = typeof(JsonParser).Assembly.GetExportedTypes()
                .Select(type => type.Name.Split('`')[0])
                .Distinct()
                .Where(name => text.Contains("`" + name + "`", StringComparison.Ordinal))
                .OrderBy(name => name, StringComparer.Ordinal)
                .ToArray();
            Assert.That(named, Is.Empty, readme);
        }

        // リンクの先を読む API は Unity の .NET に無いので、リンクの先でなく、サンプルの asmdef がすべて同じ相対パスにあるかで見る。
        [Test]
        public void EverySampleIsLinkedUnderAssetsSamples()
        {
            var kitFolders = KitFolders();
            var samplesRoot = Path.Combine(Path.GetDirectoryName(KitsRoot()), "Samples");
            var linked = Directory.Exists(samplesRoot) ? Directory.GetDirectories(samplesRoot) : Array.Empty<string>();

            foreach (var kit in kitFolders)
            {
                var samples = Member(Package(kit), "samples");
                if (samples == null)
                {
                    continue;
                }

                foreach (var sample in samples.Elements)
                {
                    var source = Path.Combine(kit, Member(sample, "path").Text);
                    var asmdefs = Directory.GetFiles(source, "*.asmdef", SearchOption.AllDirectories)
                        .Select(path => Path.GetRelativePath(source, path))
                        .ToArray();

                    Assert.That(asmdefs, Is.Not.Empty, source);
                    Assert.That(
                        linked.Any(folder => asmdefs.All(asmdef => File.Exists(Path.Combine(folder, asmdef)))),
                        Is.True,
                        source + " has no link under " + samplesRoot);
                }
            }
        }

        private static string[] KitFolders()
        {
            var kits = KitsRoot();
            if (kits == null)
            {
                Assert.Ignore("Assets/kits exists only in the game-kit repository, not in a project that installs the packages");
            }

            var folders = Directory.GetDirectories(kits).OrderBy(path => path, StringComparer.Ordinal).ToArray();
            Assert.That(folders.Select(Path.GetFileName), Does.Contain(_coreKit));
            return folders;
        }

        // Unity はプロジェクトのルートで、dotnet は bin の下で走らせるので、両方から上へ探す。
        private static string KitsRoot()
        {
            foreach (var start in new[] { Directory.GetCurrentDirectory(), TestContext.CurrentContext.TestDirectory })
            {
                for (var directory = new DirectoryInfo(start); directory != null; directory = directory.Parent)
                {
                    var kits = Path.Combine(directory.FullName, "Assets", "kits");
                    if (Directory.Exists(kits))
                    {
                        return kits;
                    }
                }
            }

            return null;
        }

        private static JsonNode Package(string kit)
        {
            var path = Path.Combine(kit, "package.json");
            Assert.That(File.Exists(path), Is.True, path);
            return new JsonParser(File.ReadAllText(path)).ParseDocument();
        }

        private static IEnumerable<KeyValuePair<string, JsonNode>> Asmdefs(string kit)
        {
            return Directory.GetFiles(kit, "*.asmdef", SearchOption.AllDirectories)
                .OrderBy(path => path, StringComparer.Ordinal)
                .Select(path => new KeyValuePair<string, JsonNode>(path, new JsonParser(File.ReadAllText(path)).ParseDocument()));
        }

        private static JsonNode Member(JsonNode node, string name)
        {
            return node.Members.FirstOrDefault(member => member.Key == name).Value;
        }
    }
}

using System;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;

namespace GameKit.DataCheck.Tests
{
    public sealed class DataCheckCommandTests
    {
        private static readonly string[] _noArguments = Array.Empty<string>();
        private static readonly string[] _genreOnly = { "topdown" };
        private static readonly string[] _relativeTopDown = { "topdown", "TopDown" };

        private DirectoryInfo _work;

        [SetUp]
        public void SetUp()
        {
            _work = Directory.CreateTempSubdirectory("check-data-");
        }

        [TearDown]
        public void TearDown()
        {
            _work.Delete(true);
        }

        [Test]
        public void TheShippedAndTheDemoJsonHaveNoError()
        {
            var root = TestRepository.Root();

            var result = TestRepository.Run(_noArguments, root);

            Assert.That(result.Lines(DataCheckCommand.ErrorLead), Is.Empty, result.ToString());
            Assert.That(result.ExitCode, Is.EqualTo(DataCheckCommand.Passed), result.ToString());
            Assert.That(result.Output, Does.Contain(DataCheckCommand.Summary(0, RepositoryLayout.Targets(root).Count)), result.ToString());
        }

        [Test]
        public void WithNoArgumentEveryKitAndItsDemoAreChecked()
        {
            var root = TestRepository.Root();

            var targets = RepositoryLayout.Targets(root);

            foreach (var genre in Genres.All)
            {
                var kit = Path.Combine(RepositoryLayout.KitsFolder(root), genre.Name);
                var samples = Path.Combine(kit, RepositoryLayout.SamplesFolder);
                Assert.That(targets.Any(t => t.Genre == genre && t.Folder == TestRepository.KitFolder(genre.Name, genre.ResourceFolder)), Is.True, genre.Name);
                Assert.That(targets.Any(t => t.Genre == genre && t.Folder.StartsWith(samples, StringComparison.Ordinal)), Is.True, genre.Name);
            }
        }

        [Test]
        public void EveryKitWithResourcesButShooterIsAGenre()
        {
            var kits = Directory.GetDirectories(RepositoryLayout.KitsFolder(TestRepository.Root()))
                .Where(kit => Directory.Exists(Path.Combine(kit, RepositoryLayout.ResourcesFolder)))
                .Select(kit => Path.GetFileName(kit))
                .Where(name => name != "shooter")
                .OrderBy(name => name, StringComparer.Ordinal)
                .ToArray();

            Assert.That(Genres.All.Select(genre => genre.Name).OrderBy(name => name, StringComparer.Ordinal).ToArray(), Is.EqualTo(kits));
            Assert.That(Genres.Find("shooter"), Is.Null);
        }

        // 調べるファイルの名前はキットの Runtime から書き写しているので、配るファイルと食い違っていないかをここで見る。
        [Test]
        public void TheFilesEachGenreReadsAreTheFilesItsKitShips()
        {
            foreach (var genre in Genres.All)
            {
                var shipped = Directory.GetFiles(TestRepository.KitFolder(genre.Name, genre.ResourceFolder), "*" + DataFolder.JsonExtension)
                    .Select(file => Path.GetFileNameWithoutExtension(file))
                    .OrderBy(name => name, StringComparer.Ordinal)
                    .ToArray();
                var known = genre.Files.Concat(genre.UncheckedFiles).OrderBy(name => name, StringComparer.Ordinal).ToArray();

                Assert.That(known, Is.EqualTo(shipped), genre.Name);
            }
        }

        [Test]
        public void AValueOutOfRangeNamesTheFileAndTheItem()
        {
            var folder = CopyKit("topdown", "TopDown");
            Rewrite(folder, "tuning.json", text => Regex.Replace(text, "\"moveSpeed\"\\s*:\\s*[0-9.]+", "\"moveSpeed\": -5"));

            var result = Check("topdown", folder);

            Assert.That(result.ExitCode, Is.EqualTo(DataCheckCommand.Failed), result.ToString());
            Assert.That(result.HasErrorNaming("tuning.json", "moveSpeed"), Is.True, result.ToString());
        }

        [Test]
        public void AMisspelledItemNamesTheFileAndTheItem()
        {
            var folder = CopyKit("topdown", "TopDown");
            Rewrite(folder, "tuning.json", text => text.Insert(text.IndexOf('{', StringComparison.Ordinal) + 1, "\"moveSpeeed\": 6,"));

            var result = Check("topdown", folder);

            Assert.That(result.ExitCode, Is.EqualTo(DataCheckCommand.Failed), result.ToString());
            Assert.That(result.HasErrorNaming("tuning.json", "moveSpeeed"), Is.True, result.ToString());
        }

        [Test]
        public void AMisspelledItemInTheFeedbackNamesTheFileAndTheItem()
        {
            var folder = CopyKit("topdown", "TopDown");
            Rewrite(folder, "feedback.json", text => ReplaceFirst(text, "\"rumble\"", "\"rumbel\""));

            var result = Check("topdown", folder);

            Assert.That(result.ExitCode, Is.EqualTo(DataCheckCommand.Failed), result.ToString());
            Assert.That(result.HasErrorNaming("feedback.json", "rumbel"), Is.True, result.ToString());
        }

        [Test]
        public void AnUnknownIdNamesTheFileAndTheItem()
        {
            var folder = CopyKit("rts", "Rts");
            Rewrite(folder, "maps.json", text => ReplaceFirst(text, "\"resourceId\": \"ore\"", "\"resourceId\": \"unobtainium\""));

            var result = Check("rts", folder);

            Assert.That(result.ExitCode, Is.EqualTo(DataCheckCommand.Failed), result.ToString());
            Assert.That(result.HasErrorNaming("maps.json", "resourceId"), Is.True, result.ToString());
        }

        // rpg の読み手は既定値に戻さず例外で断るので、その文が誤りの行になるかを見る。
        [Test]
        public void AnUnknownIdInAKitThatRefusesNamesTheFileAndTheItem()
        {
            var folder = CopyKit("rpg", "Rpg");
            Rewrite(folder, "members.json", text => ReplaceFirst(text, "\"statId\": \"maxHp\"", "\"statId\": \"maxHq\""));

            var result = Check("rpg", folder);

            Assert.That(result.ExitCode, Is.EqualTo(DataCheckCommand.Failed), result.ToString());
            Assert.That(result.HasErrorNaming("members.json", "statId"), Is.True, result.ToString());
        }

        [Test]
        public void AFileTheFolderDoesNotHaveIsOnlyNoted()
        {
            var folder = CopyKit("topdown", "TopDown");
            File.Delete(Path.Combine(folder, "feedback.json"));

            var result = Check("topdown", folder);

            Assert.That(result.ExitCode, Is.EqualTo(DataCheckCommand.Passed), result.ToString());
            Assert.That(result.HasNoteNaming("feedback.json"), Is.True, result.ToString());
        }

        [Test]
        public void AFileNoKitReaderReadsIsOnlyNoted()
        {
            var folder = CopyKit("topdown", "TopDown");
            File.WriteAllText(Path.Combine(folder, "tunning.json"), "{}");

            var result = Check("topdown", folder);

            Assert.That(result.ExitCode, Is.EqualTo(DataCheckCommand.Passed), result.ToString());
            Assert.That(result.HasNoteNaming("tunning.json"), Is.True, result.ToString());
            Assert.That(result.HasNoteNaming("input.json"), Is.True, result.ToString());
        }

        [Test]
        public void AnEmptyFolderReadsTheKitFiles()
        {
            var result = Check("adv", _work.FullName);

            Assert.That(result.ExitCode, Is.EqualTo(DataCheckCommand.Passed), result.ToString());
            Assert.That(result.HasNoteNaming("characters.json"), Is.True, result.ToString());
        }

        [Test]
        public void TheChartsOfTheSongsAreRead()
        {
            var folder = CopyKit("rhythm", "Rhythm");
            foreach (var chart in Directory.GetFiles(Path.Combine(folder, RhythmGenre.ChartsFolder)))
            {
                File.WriteAllText(chart, "{ \"versoin\": 1 }");
            }

            var result = Check("rhythm", folder);

            Assert.That(result.ExitCode, Is.EqualTo(DataCheckCommand.Failed), result.ToString());
            Assert.That(result.HasErrorNaming(RhythmGenre.ChartsFolder + "/", "versoin"), Is.True, result.ToString());
        }

        [Test]
        public void AnUnknownGenreIsRefusedWithTheUsage()
        {
            var result = TestRepository.Run(new[] { "shooter", _work.FullName }, _work.FullName);

            Assert.That(result.ExitCode, Is.EqualTo(DataCheckCommand.Refused));
            Assert.That(result.Error, Does.Contain("usage:"));
            Assert.That(result.Error, Does.Contain(Genres.Names));
        }

        [Test]
        public void AMissingFolderIsRefusedWithTheUsage()
        {
            var result = TestRepository.Run(new[] { "topdown", Path.Combine(_work.FullName, "missing") }, _work.FullName);

            Assert.That(result.ExitCode, Is.EqualTo(DataCheckCommand.Refused));
            Assert.That(result.Error, Does.Contain("usage:"));
        }

        [Test]
        public void AGenreWithoutAFolderIsRefusedWithTheUsage()
        {
            var result = TestRepository.Run(_genreOnly, _work.FullName);

            Assert.That(result.ExitCode, Is.EqualTo(DataCheckCommand.Refused));
            Assert.That(result.Error, Does.Contain("usage:"));
        }

        [Test]
        public void ARelativeFolderIsReadFromTheWorkingDirectory()
        {
            CopyKit("topdown", "TopDown");

            var result = TestRepository.Run(_relativeTopDown, _work.FullName);

            Assert.That(result.ExitCode, Is.EqualTo(DataCheckCommand.Passed), result.ToString());
            Assert.That(result.Output, Does.Contain(DataCheckCommand.Name + ": topdown TopDown"));
        }

        [Test]
        public void MakeCheckDataRunsThisCommand()
        {
            var tasks = File.ReadAllText(Path.Combine(TestRepository.Root(), ".mise", "tasks.toml"));
            var solution = File.ReadAllText(Path.Combine(TestRepository.Root(), "dotnet", "GameKit.slnx"));
            var readme = File.ReadAllText(Path.Combine(RepositoryLayout.KitsFolder(TestRepository.Root()), "core", "README.md"));

            Assert.That(readme, Does.Contain("`make check-data`"));
            Assert.That(readme, Does.Contain("make check-data topdown "));
            Assert.That(tasks, Does.Contain("[check-data]"));
            Assert.That(tasks, Does.Contain("dotnet/GameKit.DataCheck/GameKit.DataCheck.csproj"));
            Assert.That(solution, Does.Contain("GameKit.DataCheck/GameKit.DataCheck.csproj"));
            Assert.That(solution, Does.Contain("GameKit.DataCheck.Tests/GameKit.DataCheck.Tests.csproj"));
        }

        private static string ReplaceFirst(string text, string from, string to)
        {
            var at = text.IndexOf(from, StringComparison.Ordinal);
            Assert.That(at, Is.GreaterThanOrEqualTo(0), "the kit file has no " + from);
            return string.Concat(text.AsSpan(0, at), to, text.AsSpan(at + from.Length));
        }

        private static void Rewrite(string folder, string file, Func<string, string> change)
        {
            var path = Path.Combine(folder, file);
            var text = File.ReadAllText(path);
            var changed = change(text);
            Assert.That(changed, Is.Not.EqualTo(text), "the test did not change " + file);
            File.WriteAllText(path, changed);
        }

        private string CopyKit(string genre, string resourceFolder)
        {
            var folder = Path.Combine(_work.FullName, resourceFolder);
            Directory.CreateDirectory(folder);
            TestRepository.CopyJson(TestRepository.KitFolder(genre, resourceFolder), folder);
            return folder;
        }

        private CommandResult Check(string genre, string folder)
        {
            return TestRepository.Run(new[] { genre, folder }, _work.FullName);
        }
    }
}

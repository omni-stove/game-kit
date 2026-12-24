using System.Collections.Generic;
using System.Globalization;
using System.IO;
using NUnit.Framework;

namespace GameKit.DataCheck.Tests
{
    internal static class TestRepository
    {
        public static string Root()
        {
            var root = RepositoryLayout.FindRoot(TestContext.CurrentContext.TestDirectory);
            if (root == null)
            {
                Assert.Fail("Assets/kits is not above " + TestContext.CurrentContext.TestDirectory);
            }

            return root;
        }

        public static string KitFolder(string genre, string resourceFolder)
        {
            return Path.Combine(RepositoryLayout.KitsFolder(Root()), genre, RepositoryLayout.ResourcesFolder, resourceFolder);
        }

        // キットの JSON を (Charts などの下のフォルダも含めて) to に写す。
        public static void CopyJson(string from, string to)
        {
            foreach (var file in Directory.GetFiles(from, "*" + DataFolder.JsonExtension, SearchOption.AllDirectories))
            {
                var target = Path.Combine(to, Path.GetRelativePath(from, file));
                Directory.CreateDirectory(Path.GetDirectoryName(target));
                File.Copy(file, target);
            }
        }

        public static CommandResult Run(IReadOnlyList<string> args, string workingDirectory)
        {
            using var output = new StringWriter(CultureInfo.InvariantCulture);
            using var error = new StringWriter(CultureInfo.InvariantCulture);
            var exitCode = DataCheckCommand.Run(args, output, error, workingDirectory, KitFiles.Embedded);
            return new CommandResult(exitCode, output.ToString(), error.ToString());
        }
    }
}

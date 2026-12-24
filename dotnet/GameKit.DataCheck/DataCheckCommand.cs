using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;

namespace GameKit.DataCheck
{
    public static class DataCheckCommand
    {
        public const int Passed = 0;
        public const int Failed = 1;
        public const int Refused = 2;

        public const string ErrorLead = "error: ";
        public const string NoteLead = "note: ";
        public const string Name = "check-data";

        // workingDirectory は相対のフォルダを解く基点で、引数が無いときはそこから上へリポジトリの根を探す。
        public static int Run(IReadOnlyList<string> args, TextWriter output, TextWriter error, string workingDirectory, KitFiles kitFiles)
        {
            if (args == null)
            {
                throw new ArgumentNullException(nameof(args));
            }

            if (output == null)
            {
                throw new ArgumentNullException(nameof(output));
            }

            if (error == null)
            {
                throw new ArgumentNullException(nameof(error));
            }

            if (string.IsNullOrEmpty(workingDirectory))
            {
                throw new ArgumentException("the working directory must not be empty", nameof(workingDirectory));
            }

            if (kitFiles == null)
            {
                throw new ArgumentNullException(nameof(kitFiles));
            }

            if (args.Count == 1 && (args[0] == "-h" || args[0] == "--help"))
            {
                WriteUsage(output);
                return Passed;
            }

            IReadOnlyList<CheckTarget> targets;
            switch (args.Count)
            {
                case 0:
                    var root = RepositoryLayout.FindRoot(workingDirectory);
                    if (root == null)
                    {
                        return Refuse(error, "no Assets/kits was found in " + workingDirectory + " or above it; pass a genre and a JSON folder");
                    }

                    targets = RepositoryLayout.Targets(root);
                    break;
                case 2:
                    var genre = Genres.Find(args[0]);
                    if (genre == null)
                    {
                        return Refuse(error, "'" + args[0] + "' is not a genre this command checks");
                    }

                    if (string.IsNullOrWhiteSpace(args[1]))
                    {
                        return Refuse(error, "the JSON folder must not be empty");
                    }

                    var folder = Path.IsPathRooted(args[1]) ? args[1] : Path.Combine(workingDirectory, args[1]);
                    if (!Directory.Exists(folder))
                    {
                        return Refuse(error, "no folder '" + args[1] + "' was found");
                    }

                    targets = new[] { new CheckTarget(genre, folder) };
                    break;
                default:
                    return Refuse(error, "pass no argument, or a genre and a JSON folder");
            }

            var errors = 0;
            foreach (var target in targets)
            {
                var report = DataChecker.Check(target.Genre, target.Folder, kitFiles, workingDirectory);
                output.WriteLine(Name + ": " + target.Genre.Name + " " + PathDisplay.Of(workingDirectory, target.Folder));
                foreach (var note in report.Notes)
                {
                    output.WriteLine(NoteLead + note);
                }

                foreach (var line in report.Errors)
                {
                    output.WriteLine(ErrorLead + line);
                }

                errors += report.Errors.Count;
            }

            output.WriteLine(Summary(errors, targets.Count));
            return errors == 0 ? Passed : Failed;
        }

        public static string Summary(int errors, int folders)
        {
            return Name + ": " + Count(errors, "error") + " in " + Count(folders, "folder");
        }

        public static void WriteUsage(TextWriter writer)
        {
            if (writer == null)
            {
                throw new ArgumentNullException(nameof(writer));
            }

            writer.WriteLine("usage: make check-data [<genre> <folder>]");
            writer.WriteLine("  Reads the JSON in <folder> with the readers of the <genre> kit and prints one line per error, naming the file, the item and the reason.");
            writer.WriteLine("  With no arguments, checks the Resources of every kit and of its demo in this repository.");
            writer.WriteLine("  A file the folder does not have is read from the kit, as Play does, and only noted.");
            writer.WriteLine("  Exits 0 with no error, 1 with an error, and 2 when the arguments are refused.");
            writer.WriteLine("  genres: " + Genres.Names);
        }

        private static int Refuse(TextWriter error, string reason)
        {
            error.WriteLine(Name + ": " + reason);
            WriteUsage(error);
            return Refused;
        }

        private static string Count(int count, string noun)
        {
            return count.ToString(CultureInfo.InvariantCulture) + " " + noun + (count == 1 ? string.Empty : "s");
        }
    }
}

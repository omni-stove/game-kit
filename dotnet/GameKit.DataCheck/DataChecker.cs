using System;
using System.Collections.Generic;
using System.IO;
using GameKit.Core;

namespace GameKit.DataCheck
{
    public static class DataChecker
    {
        // displayRoot は誤りの文に出すパスを短くする基点。null ならパスをそのまま出す。
        public static CheckReport Check(Genre genre, string folder, KitFiles kitFiles, string displayRoot = null)
        {
            if (genre == null)
            {
                throw new ArgumentNullException(nameof(genre));
            }

            if (kitFiles == null)
            {
                throw new ArgumentNullException(nameof(kitFiles));
            }

            var report = new CheckReport();
            var data = new DataFolder(folder, genre.Name, genre.ResourceFolder, kitFiles, report, displayRoot);
            if (!Directory.Exists(folder))
            {
                report.Error(data.Display(folder) + ": the folder does not exist");
                return report;
            }

            NoteFilesNotRead(genre, data, report);

            var problems = new List<string>();
            try
            {
                genre.Read(data, problems);
            }
            catch (TuningJsonException e)
            {
                problems.Add(genre.Tag + " " + e.Message);
            }
            catch (ArgumentException e)
            {
                problems.Add(genre.Tag + " the readers stopped: " + e.Message);
            }
            catch (InvalidOperationException e)
            {
                problems.Add(genre.Tag + " the readers stopped: " + e.Message);
            }
            catch (FormatException e)
            {
                problems.Add(genre.Tag + " the readers stopped: " + e.Message);
            }

            foreach (var line in problems)
            {
                if (!data.IsMissingLine(genre.Tag, line))
                {
                    report.Error(line);
                }
            }

            return report;
        }

        private static void NoteFilesNotRead(Genre genre, DataFolder data, CheckReport report)
        {
            foreach (var file in genre.UncheckedFiles)
            {
                if (data.Has(file))
                {
                    report.Note(data.DisplayNameOf(file) + ": read by Unity's Input System in Play, which this check does not load; not checked");
                }
            }

            foreach (var file in data.JsonFiles())
            {
                if (!Contains(genre.Files, file) && !Contains(genre.UncheckedFiles, file))
                {
                    report.Note(data.DisplayNameOf(file) + ": the " + genre.Name + " kit reads no file of this name; not checked");
                }
            }
        }

        private static bool Contains(IReadOnlyList<string> names, string name)
        {
            foreach (var candidate in names)
            {
                if (string.Equals(candidate, name, StringComparison.Ordinal))
                {
                    return true;
                }
            }

            return false;
        }
    }
}

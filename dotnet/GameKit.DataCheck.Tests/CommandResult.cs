using System;
using System.Collections.Generic;
using System.Globalization;

namespace GameKit.DataCheck.Tests
{
    internal sealed class CommandResult
    {
        public CommandResult(int exitCode, string output, string error)
        {
            ExitCode = exitCode;
            Output = output;
            Error = error;
        }

        public int ExitCode { get; }

        public string Output { get; }

        public string Error { get; }

        public IReadOnlyList<string> Lines(string lead)
        {
            var lines = new List<string>();
            foreach (var line in Output.Split('\n'))
            {
                var trimmed = line.TrimEnd('\r');
                if (trimmed.StartsWith(lead, StringComparison.Ordinal))
                {
                    lines.Add(trimmed);
                }
            }

            return lines;
        }

        // 1 行の誤りに file と item がどちらも出ているか。ファイルと項目が同じ行に出ることを見るため。
        public bool HasErrorNaming(string file, string item)
        {
            return HasLine(DataCheckCommand.ErrorLead, file, item);
        }

        public bool HasNoteNaming(string file)
        {
            return HasLine(DataCheckCommand.NoteLead, file, file);
        }

        public override string ToString()
        {
            return "exit " + ExitCode.ToString(CultureInfo.InvariantCulture) + "\n" + Output + Error;
        }

        private bool HasLine(string lead, string first, string second)
        {
            foreach (var line in Lines(lead))
            {
                if (line.Contains(first, StringComparison.Ordinal) && line.Contains(second, StringComparison.Ordinal))
                {
                    return true;
                }
            }

            return false;
        }
    }
}

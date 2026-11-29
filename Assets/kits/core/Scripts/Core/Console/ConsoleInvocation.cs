using System;
using System.Collections.Generic;
using System.Globalization;

namespace GameKit.Core
{
    public sealed class ConsoleInvocation
    {
        public ConsoleInvocation(ConsoleCommandDefinition command, ConsoleCommandLine line)
        {
            Command = command ?? throw new ArgumentNullException(nameof(command));
            Line = line ?? throw new ArgumentNullException(nameof(line));
        }

        public ConsoleCommandDefinition Command { get; }

        public ConsoleCommandLine Line { get; }

        public string Target => Line.Target;

        public IReadOnlyList<string> Arguments => Line.Arguments;

        public int Count => Line.Arguments.Count;

        public string Text(int index, string fallback = null)
        {
            return index >= 0 && index < Count ? Arguments[index] : fallback;
        }

        // 端末の言語設定で `1,5` と `1.5` の読みが変わらないよう、数はいつも InvariantCulture で読む。
        public bool TryInt(int index, out int value)
        {
            value = 0;
            var text = Text(index);
            return text != null && int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out value);
        }

        public bool TryFloat(int index, out float value)
        {
            value = 0f;
            var text = Text(index);
            return text != null
                && float.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out value)
                && !float.IsNaN(value)
                && !float.IsInfinity(value);
        }

        // Fallout の `tgm 1` のように、オンオフを 1/0 でも書けるようにする。
        public bool TryBool(int index, out bool value)
        {
            value = false;
            var text = Text(index);
            if (text == null)
            {
                return false;
            }

            if (text == "1" || string.Equals(text, "true", StringComparison.OrdinalIgnoreCase) || string.Equals(text, "on", StringComparison.OrdinalIgnoreCase))
            {
                value = true;
                return true;
            }

            return text == "0" || string.Equals(text, "false", StringComparison.OrdinalIgnoreCase) || string.Equals(text, "off", StringComparison.OrdinalIgnoreCase);
        }
    }
}

using System;
using System.Collections.Generic;
using System.Text;

namespace GameKit.Core
{
    public sealed class ConsoleCommandLine
    {
        public const char Separator = ';';
        public const char Quote = '"';
        public const char Escape = '\\';
        public const char TargetSeparator = '.';

        public ConsoleCommandLine(string name, IReadOnlyList<string> arguments = null, string target = null)
        {
            Name = SpecLists.Id(name, nameof(name));
            Target = target == null ? string.Empty : target.Trim();
            Arguments = arguments == null ? Array.Empty<string>() : (IReadOnlyList<string>)Array.AsReadOnly(Copy(arguments));
        }

        // `player.additem` の `player` のように、コマンドを向ける相手。書かなければ空。
        public string Target { get; }

        public string Name { get; }

        public IReadOnlyList<string> Arguments { get; }

        public ConsoleCommandLine WithMoreArguments(IReadOnlyList<string> more)
        {
            if (more == null || more.Count == 0)
            {
                return this;
            }

            var all = new List<string>(Arguments.Count + more.Count);
            all.AddRange(Arguments);
            all.AddRange(more);
            return new ConsoleCommandLine(Name, all, Target);
        }

        public static bool IsName(string name)
        {
            if (string.IsNullOrEmpty(name))
            {
                return false;
            }

            foreach (var c in name)
            {
                if (char.IsWhiteSpace(c) || c == Separator || c == Quote || c == Escape || c == TargetSeparator)
                {
                    return false;
                }
            }

            return true;
        }

        // 1 行に `;` で区切って複数のコマンドを書ける。区切りだけの行は Empty で断る。
        public static ConsoleRefusal Split(string line, out IReadOnlyList<ConsoleCommandLine> commands)
        {
            if (line == null)
            {
                throw new ArgumentNullException(nameof(line));
            }

            commands = Array.Empty<ConsoleCommandLine>();
            var found = new List<ConsoleCommandLine>();
            var tokens = new List<string>();
            var token = new StringBuilder();
            var inToken = false;
            var quoted = false;
            for (var i = 0; i < line.Length; i++)
            {
                var c = line[i];
                if (quoted)
                {
                    if (c == Escape && i + 1 < line.Length && (line[i + 1] == Quote || line[i + 1] == Escape))
                    {
                        token.Append(line[++i]);
                    }
                    else if (c == Quote)
                    {
                        quoted = false;
                    }
                    else
                    {
                        token.Append(c);
                    }

                    continue;
                }

                if (c == Quote)
                {
                    quoted = true;
                    inToken = true;
                }
                else if (c == Separator)
                {
                    EndToken(tokens, token, ref inToken);
                    AddCommand(found, tokens);
                }
                else if (char.IsWhiteSpace(c))
                {
                    EndToken(tokens, token, ref inToken);
                }
                else
                {
                    token.Append(c);
                    inToken = true;
                }
            }

            if (quoted)
            {
                return ConsoleRefusal.UnclosedQuote;
            }

            EndToken(tokens, token, ref inToken);
            AddCommand(found, tokens);
            if (found.Count == 0)
            {
                return ConsoleRefusal.Empty;
            }

            commands = found.AsReadOnly();
            return ConsoleRefusal.None;
        }

        private static void EndToken(List<string> tokens, StringBuilder token, ref bool inToken)
        {
            if (!inToken)
            {
                return;
            }

            tokens.Add(token.ToString());
            token.Clear();
            inToken = false;
        }

        private static void AddCommand(List<ConsoleCommandLine> found, List<string> tokens)
        {
            if (tokens.Count == 0)
            {
                return;
            }

            var head = tokens[0];
            var arguments = tokens.GetRange(1, tokens.Count - 1);
            tokens.Clear();

            // 空の引数 `""` を先頭に書いた行はコマンド名が無いので、知らないコマンドとして断らせる。
            if (head.Length == 0 || head.Trim().Length == 0)
            {
                found.Add(new ConsoleCommandLine("\"\"", arguments));
                return;
            }

            var dot = head.IndexOf(TargetSeparator);
            // 引用符で囲んだ `"player. "` は `.` のあとが空白だけになるので、`god.` と同じく head 全体を名前にする。
            if (dot > 0 && head.Substring(dot + 1).Trim().Length > 0)
            {
                found.Add(new ConsoleCommandLine(head.Substring(dot + 1), arguments, head.Substring(0, dot)));
                return;
            }

            found.Add(new ConsoleCommandLine(head, arguments));
        }

        private static string[] Copy(IReadOnlyList<string> arguments)
        {
            var copy = new string[arguments.Count];
            for (var i = 0; i < copy.Length; i++)
            {
                copy[i] = arguments[i] ?? throw new ArgumentException("arguments must not contain null", nameof(arguments));
            }

            return copy;
        }
    }
}

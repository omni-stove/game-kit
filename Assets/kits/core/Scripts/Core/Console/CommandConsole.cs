using System;
using System.Collections.Generic;

namespace GameKit.Core
{
    // コマンドの意味はゲームが Register で渡し、名前・引数の数・チートかどうかは CommandConsoleSpec のデータで決める。
    public sealed class CommandConsole
    {
        private readonly Dictionary<string, Func<ConsoleInvocation, ConsoleResult>> _handlers;
        private readonly bool _developmentBuild;

        public CommandConsole(CommandConsoleSpec spec, bool developmentBuild = true)
        {
            Spec = spec ?? throw new ArgumentNullException(nameof(spec));
            _developmentBuild = developmentBuild;
            _handlers = new Dictionary<string, Func<ConsoleInvocation, ConsoleResult>>(spec.NameComparer);
            History = new ConsoleHistory(spec.HistoryLimit);
        }

        public event Action<ConsoleCommandDefinition> CheatUsed;

        public CommandConsoleSpec Spec { get; }

        public ConsoleHistory History { get; }

        public bool IsEnabled => Spec.Enabled && (!Spec.DevelopmentOnly || _developmentBuild);

        // オンライン対戦に入ったらゲームが立てる。
        public bool Online { get; set; }

        // 実績や記録を止めるかの判断にゲームが使う。一度立ったら、コンソールを作り直すまで戻さない。
        public bool CheatsUsed { get; private set; }

        public void Register(string id, Func<ConsoleInvocation, ConsoleResult> handler)
        {
            if (handler == null)
            {
                throw new ArgumentNullException(nameof(handler));
            }

            var command = Spec.FindCommand(id);
            if (command == null)
            {
                throw new ArgumentException("command '" + id + "' is not declared in the console spec", nameof(id));
            }

            if (_handlers.ContainsKey(command.Id))
            {
                throw new ArgumentException("command '" + command.Id + "' is already registered", nameof(id));
            }

            _handlers.Add(command.Id, handler);
        }

        public bool Unregister(string id)
        {
            return id != null && _handlers.Remove(id);
        }

        public bool IsRegistered(string id)
        {
            return id != null && _handlers.ContainsKey(id);
        }

        public IReadOnlyList<ConsoleOutcome> Submit(string line)
        {
            if (line == null)
            {
                throw new ArgumentNullException(nameof(line));
            }

            if (!IsEnabled)
            {
                return Single(ConsoleRefusal.Disabled);
            }

            if (line.Length > Spec.MaxLineLength)
            {
                return Single(ConsoleRefusal.TooLong);
            }

            var refusal = ConsoleCommandLine.Split(line, out var typed);
            if (refusal == ConsoleRefusal.Empty)
            {
                return Single(refusal);
            }

            // 引用符を閉じ忘れた行も、↑ で呼び戻して直せるよう履歴に残す。
            History.Add(line);
            if (refusal != ConsoleRefusal.None)
            {
                return Single(refusal);
            }

            var commands = Expand(typed);
            var outcomes = new List<ConsoleOutcome>(commands.Count);
            var stopped = false;
            foreach (var command in commands)
            {
                if (stopped)
                {
                    outcomes.Add(new ConsoleOutcome(command, Spec.FindCommand(command.Name), ConsoleRefusal.Skipped));
                    continue;
                }

                // チートコードの別名が途中で断られたとき、残りだけが効いて半端な状態にならないよう、そこで止める。
                var outcome = Run(command);
                outcomes.Add(outcome);
                stopped = !outcome.Ran;
            }

            return outcomes.AsReadOnly();
        }

        // 打ちかけの名前に続くコマンドと別名の名前を返す。`player.ad` のように相手を書いていれば、相手を付けたまま返す。
        public IReadOnlyList<string> Complete(string prefix)
        {
            if (prefix == null)
            {
                throw new ArgumentNullException(nameof(prefix));
            }

            var head = string.Empty;
            var name = prefix.TrimStart();
            var dot = name.IndexOf(ConsoleCommandLine.TargetSeparator);
            if (dot > 0)
            {
                head = name.Substring(0, dot + 1);
                name = name.Substring(dot + 1);
            }

            var comparison = Spec.CaseSensitive ? StringComparison.Ordinal : StringComparison.OrdinalIgnoreCase;
            var found = new List<string>();
            foreach (var command in Spec.Commands)
            {
                if (command.Id.StartsWith(name, comparison))
                {
                    found.Add(head + command.Id);
                }
            }

            // 別名は相手を取らないので、相手を書いた行には出さない。
            if (head.Length == 0)
            {
                foreach (var alias in Spec.Aliases)
                {
                    if (alias.Name.StartsWith(name, comparison))
                    {
                        found.Add(alias.Name);
                    }
                }
            }

            found.Sort(StringComparer.OrdinalIgnoreCase);
            return found.AsReadOnly();
        }

        private static ConsoleOutcome[] Single(ConsoleRefusal refusal)
        {
            return new[] { new ConsoleOutcome(null, null, refusal) };
        }

        // 別名のあとに打った引数は、別名の最後のコマンドに足す。`give 500` を `money add` の別名で `money add 500` と打てるようにするため。
        private List<ConsoleCommandLine> Expand(IReadOnlyList<ConsoleCommandLine> typed)
        {
            var expanded = new List<ConsoleCommandLine>(typed.Count);
            foreach (var command in typed)
            {
                var alias = command.Target.Length == 0 ? Spec.FindAlias(command.Name) : null;
                if (alias == null)
                {
                    expanded.Add(command);
                    continue;
                }

                for (var i = 0; i < alias.Commands.Count; i++)
                {
                    var line = alias.Commands[i];
                    expanded.Add(i == alias.Commands.Count - 1 ? line.WithMoreArguments(command.Arguments) : line);
                }
            }

            return expanded;
        }

        private ConsoleOutcome Run(ConsoleCommandLine line)
        {
            var command = Spec.FindCommand(line.Name);
            if (command == null)
            {
                return new ConsoleOutcome(line, null, ConsoleRefusal.UnknownCommand);
            }

            if (command.Cheat && Online && !Spec.CheatsOnline)
            {
                return new ConsoleOutcome(line, command, ConsoleRefusal.CheatsOffline);
            }

            var counted = command.CheckArguments(line.Arguments.Count);
            if (counted != ConsoleRefusal.None)
            {
                return new ConsoleOutcome(line, command, counted);
            }

            if (!_handlers.TryGetValue(command.Id, out var handler))
            {
                return new ConsoleOutcome(line, command, ConsoleRefusal.NotRegistered);
            }

            ConsoleResult result;
            try
            {
                result = handler(new ConsoleInvocation(command, line));
            }
            catch (Exception e)
            {
                // 1 つのコマンドの誤りでコンソールごと使えなくならないよう、投げた例外は結果として返す。
                return new ConsoleOutcome(line, command, ConsoleRefusal.Threw, null, e);
            }

            result ??= ConsoleResult.Ok();
            if (!result.Succeeded)
            {
                return new ConsoleOutcome(line, command, ConsoleRefusal.Failed, result);
            }

            if (command.Cheat)
            {
                CheatsUsed = true;
                CheatUsed?.Invoke(command);
            }

            return new ConsoleOutcome(line, command, ConsoleRefusal.None, result);
        }
    }
}

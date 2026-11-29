using System;
using System.Collections.Generic;
using GameKit.Core;
using UnityEngine;

namespace GameKit.Runtime
{
    // 入力欄と文字の表示はゲームの UI が持ち、ここは開閉・コマンドの実行・ログだけを持つ。
    [DisallowMultipleComponent]
    public sealed class CommandConsoleHost : MonoBehaviour
    {
        public const string LogTag = "[Console]";

        [SerializeField, Tooltip("コマンド・別名・チートの扱いの JSON。空なら Resources/" + CommandConsoleJson.ResourcePath + " から読み、それも無ければコマンド無しで開く")]
        private AssetOverride<TextAsset> _tuning;

        private Dictionary<string, Func<ConsoleInvocation, ConsoleResult>> _handlers =
            new Dictionary<string, Func<ConsoleInvocation, ConsoleResult>>(StringComparer.Ordinal);

        private CommandConsole _console;
        private bool _online;

        public event Action<bool> OpenChanged;

        public event Action<ConsoleCommandDefinition> CheatUsed;

        public CommandConsole Console => _console ??= Build(LoadSpec());

        public bool IsOpen { get; private set; }

        public bool Online
        {
            get => _online;
            set
            {
                _online = value;
                Console.Online = value;
            }
        }

        public static CommandConsoleSpec ReadSpec(string text, string sourceName)
        {
            if (text == null)
            {
                return CommandConsoleSpec.Default;
            }

            try
            {
                return CommandConsoleJson.Parse(text, sourceName);
            }
            catch (TuningJsonException e)
            {
                // 誤りでゲームを止めず、コマンド無しで続けて誤りの場所をログに残す。
                Debug.LogError($"{LogTag} {e.Message}; using the built-in defaults");
                return CommandConsoleSpec.Default;
            }
        }

        // 差し替えても、登録した処理とオンラインかどうかは引き継ぐ。チートを使った印は新しいコンソールでは消える。
        public void Use(CommandConsoleSpec spec)
        {
            if (spec == null)
            {
                throw new ArgumentNullException(nameof(spec));
            }

            var built = Build(spec);
            if (_console != null)
            {
                _console.CheatUsed -= OnCheatUsed;
            }

            _console = built;
        }

        // データに無いコマンドはここで断られるので、登録の誤りは起動時に分かる。
        public void Register(string id, Func<ConsoleInvocation, ConsoleResult> handler)
        {
            Console.Register(id, handler);
            _handlers.Add(Console.Spec.FindCommand(id).Id, handler);
        }

        public bool Unregister(string id)
        {
            if (id == null)
            {
                return false;
            }

            // Spec に無くなって使えない処理も、ここで消せるようにする。
            var removed = _handlers.Remove(id);
            var command = Console.Spec.FindCommand(id);
            if (command != null)
            {
                removed |= Console.Unregister(command.Id);
            }

            return removed;
        }

        public bool Open()
        {
            if (IsOpen || !Console.IsEnabled)
            {
                return false;
            }

            IsOpen = true;
            Debug.Log($"{LogTag} opened", this);
            OpenChanged?.Invoke(true);
            return true;
        }

        public bool Close()
        {
            if (!IsOpen)
            {
                return false;
            }

            IsOpen = false;
            Debug.Log($"{LogTag} closed", this);
            OpenChanged?.Invoke(false);
            return true;
        }

        public bool Toggle()
        {
            return IsOpen ? Close() : Open();
        }

        // 閉じていても動かすのは、テストや起動引数からも同じ口でコマンドを流せるようにするため。
        public IReadOnlyList<ConsoleOutcome> Submit(string line)
        {
            var outcomes = Console.Submit(line);
            foreach (var outcome in outcomes)
            {
                Log(outcome);
            }

            return outcomes;
        }

        private CommandConsole Build(CommandConsoleSpec spec)
        {
            var console = new CommandConsole(spec, Debug.isDebugBuild) { Online = _online };
            // 比較は新しい Spec に合わせ、キーも新しい Id に付け直す。
            var rekeyed = new Dictionary<string, Func<ConsoleInvocation, ConsoleResult>>(spec.NameComparer);
            foreach (var pair in _handlers)
            {
                var command = console.Spec.FindCommand(pair.Key);
                var key = command != null ? command.Id : pair.Key;
                if (rekeyed.ContainsKey(key))
                {
                    // 新しい比較で同じキーに重なったら、先に登録したほうを残す。
                    Debug.LogWarning($"{LogTag} command '{pair.Key}' collides with '{key}' in the new console spec; dropped", this);
                    continue;
                }

                if (command == null)
                {
                    Debug.LogWarning($"{LogTag} command '{pair.Key}' is not in the new console spec; dropped", this);
                    rekeyed.Add(key, pair.Value);
                    continue;
                }

                console.Register(command.Id, pair.Value);
                rekeyed.Add(key, pair.Value);
            }

            // 最後まで通ってから購読と差し替えをするので、途中で投げても古いコンソールの購読は残る。
            console.CheatUsed += OnCheatUsed;
            _handlers = rekeyed;

            return console;
        }

        private void OnCheatUsed(ConsoleCommandDefinition command)
        {
            Debug.Log($"{LogTag} cheat used id={command.Id}", this);
            if (CheatUsed == null)
            {
                return;
            }

            // 1 つの購読先が投げても、ほかの購読先 (実績を止める・記録に印を付ける) を止めない。
            foreach (var handler in CheatUsed.GetInvocationList())
            {
                try
                {
                    ((Action<ConsoleCommandDefinition>)handler)(command);
                }
                catch (Exception e)
                {
                    Debug.LogError($"{LogTag} a {nameof(CheatUsed)} handler threw: {e.Message}", this);
                    Debug.LogException(e, this);
                }
            }
        }

        private void Log(ConsoleOutcome outcome)
        {
            var name = outcome.Command != null ? outcome.Command.Id : outcome.Line != null ? outcome.Line.Name : "-";
            if (outcome.Refusal == ConsoleRefusal.Threw)
            {
                Debug.LogError($"{LogTag} command '{name}' threw: {outcome.Error.Message}", this);
                Debug.LogException(outcome.Error, this);
                return;
            }

            Debug.Log($"{LogTag} ran id={name} refusal={outcome.Refusal}", this);
        }

        private void OnDisable()
        {
            Close();
        }

        private CommandConsoleSpec LoadSpec()
        {
            var tuning = _tuning.Resolve(() => Resources.Load<TextAsset>(CommandConsoleJson.ResourcePath));
            return ReadSpec(tuning != null ? tuning.text : null, tuning != null ? tuning.name : CommandConsoleJson.ResourcePath);
        }
    }
}

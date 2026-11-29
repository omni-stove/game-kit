using System;

namespace GameKit.Core
{
    public sealed class ConsoleOutcome
    {
        public ConsoleOutcome(ConsoleCommandLine line, ConsoleCommandDefinition command, ConsoleRefusal refusal, ConsoleResult result = null, Exception error = null)
        {
            Line = line;
            Command = command;
            Refusal = SpecGuard.Defined(refusal, nameof(refusal));
            Result = result;
            Error = error;
        }

        // 行を読めずに断ったときは null
        public ConsoleCommandLine Line { get; }

        // 知らないコマンドなら null
        public ConsoleCommandDefinition Command { get; }

        public ConsoleRefusal Refusal { get; }

        public bool Ran => Refusal == ConsoleRefusal.None;

        // 処理を呼ばなかったか、処理が投げたときは null
        public ConsoleResult Result { get; }

        // Threw のときだけ
        public Exception Error { get; }
    }
}

using System;
using System.Collections.Generic;

namespace GameKit.Core
{
    // 画面に出す文言は言語ごとにゲームが引くので、キーと差し込む値だけを返す。
    public sealed class ConsoleResult
    {
        private ConsoleResult(bool succeeded, string messageKey, IReadOnlyList<string> arguments)
        {
            Succeeded = succeeded;
            MessageKey = SpecGuard.NameKey(messageKey);
            Arguments = arguments == null ? Array.Empty<string>() : (IReadOnlyList<string>)Array.AsReadOnly(Copy(arguments));
        }

        public bool Succeeded { get; }

        // 空なら出す文言無し。
        public string MessageKey { get; }

        public IReadOnlyList<string> Arguments { get; }

        public static ConsoleResult Ok(string messageKey = null, params string[] arguments)
        {
            return new ConsoleResult(true, messageKey, arguments);
        }

        public static ConsoleResult Fail(string messageKey = null, params string[] arguments)
        {
            return new ConsoleResult(false, messageKey, arguments);
        }

        private static string[] Copy(IReadOnlyList<string> arguments)
        {
            var copy = new string[arguments.Count];
            for (var i = 0; i < copy.Length; i++)
            {
                copy[i] = arguments[i] ?? string.Empty;
            }

            return copy;
        }
    }
}

using System;
using System.IO;

namespace GameKit.Core
{
    // 置き場の読み書きで起きる、遊びを止めるほどではない失敗を拾い、理由を受け手に渡す。
    // ここで拾うのは置き場と中身の失敗だけにする。引数の誤りまで拾うと、呼び手の誤りが黙って「セーブが無い」に化けるため。
    public static class SaveText
    {
        // slot に何も無ければ null。読めなければ理由を problem に渡して null を返す。
        public static string Read(ISaveStorage storage, string slot, Action<string> problem)
        {
            Require(storage, slot, problem);
            try
            {
                return storage.TryRead(slot, out var text) ? text : null;
            }
            catch (IOException e)
            {
                problem(CouldNotRead(slot, e.Message));
                return null;
            }
            catch (UnauthorizedAccessException e)
            {
                problem(CouldNotRead(slot, e.Message));
                return null;
            }
        }

        // parse が FormatException で断った中身も、読めなかったセーブとして null を返す。
        public static T Read<T>(ISaveStorage storage, string slot, Func<string, T> parse, Action<string> problem)
            where T : class
        {
            if (parse == null)
            {
                throw new ArgumentNullException(nameof(parse));
            }

            var text = Read(storage, slot, problem);
            if (text == null)
            {
                return null;
            }

            try
            {
                return parse(text);
            }
            catch (FormatException e)
            {
                problem(e.Message);
                return null;
            }
        }

        // 書けたら true。書けなければ理由を problem に渡して false を返す。
        public static bool Write(ISaveStorage storage, string slot, string text, Action<string> problem)
        {
            Require(storage, slot, problem);
            if (text == null)
            {
                throw new ArgumentNullException(nameof(text));
            }

            try
            {
                storage.Write(slot, text);
                return true;
            }
            catch (IOException e)
            {
                problem(e.Message);
                return false;
            }
            catch (UnauthorizedAccessException e)
            {
                problem(e.Message);
                return false;
            }
        }

        public static string CouldNotRead(string slot, string reason)
        {
            return "the save '" + slot + "' could not be read: " + reason;
        }

        private static void Require(ISaveStorage storage, string slot, Action<string> problem)
        {
            if (storage == null)
            {
                throw new ArgumentNullException(nameof(storage));
            }

            if (slot == null)
            {
                throw new ArgumentNullException(nameof(slot));
            }

            if (problem == null)
            {
                throw new ArgumentNullException(nameof(problem));
            }
        }
    }
}

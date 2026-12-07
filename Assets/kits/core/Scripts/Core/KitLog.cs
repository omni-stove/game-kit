using System;

namespace GameKit.Core
{
    // 入力と文の表を読めなかったときのログの行。kit ごとに違うのは頭に付ける Tag ([Rpg] など) だけなので、Tag を受けて組み立てる。
    public static class KitLog
    {
        public static string InputMissing(string tag, string resourcePath)
        {
            return Checked(tag) + " no input actions at Resources/" + resourcePath + ".json; the game cannot be played";
        }

        public static string InputRejected(string tag, string name, string message)
        {
            return Checked(tag) + " the input actions '" + name + "' could not be used: " + message;
        }

        public static string StringsRejected(string tag, string name, string message)
        {
            return Checked(tag) + " the strings '" + name + "' could not be read (" + message + "); showing the keys instead";
        }

        private static string Checked(string tag)
        {
            return tag ?? throw new ArgumentNullException(nameof(tag));
        }
    }
}

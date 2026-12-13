using System;

namespace GameKit.Core
{
    // 内容の JSON を既定値に戻したときのログの行。kit ごとに違うのは頭に付ける Tag ([Arena] など) だけなので、Tag を受けて組み立てる。
    public static class ContentLog
    {
        public static string SourceMissing(string tag, string name)
        {
            return Checked(tag) + " no '" + name + "' was found; using the built-in defaults";
        }

        public static string SourceRejected(string tag, string message)
        {
            return Checked(tag) + " " + message + "; using the built-in defaults";
        }

        // ファイルごとには読めたが、ファイルをまたぐ合わせが取れず全部を既定値に戻したとき。
        public static string ContentRejected(string tag, string message)
        {
            return Checked(tag) + " the JSON files do not fit together (" + message + "); using the built-in defaults for all of them";
        }

        // ファイルは読めたが、キーの文字列で書く項目に知らないキーがあり、その項目だけ既定のキーに戻したとき。
        public static string UnknownKey(string tag, string item, string key, string fallbackKey)
        {
            return Checked(tag) + " '" + item + "' has the unknown key '" + key + "'; using '" + fallbackKey + "'";
        }

        // 引いた Id が data に無く、今のものをそのまま使い続けるとき。what は何を引いたか (clip など)。
        public static string UnknownId(string tag, string what, string id)
        {
            if (what == null)
            {
                throw new ArgumentNullException(nameof(what));
            }

            return Checked(tag) + " no " + what + " '" + id + "' was found; keeping the current one";
        }

        private static string Checked(string tag)
        {
            return tag ?? throw new ArgumentNullException(nameof(tag));
        }
    }
}

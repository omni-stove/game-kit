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

        private static string Checked(string tag)
        {
            return tag ?? throw new ArgumentNullException(nameof(tag));
        }
    }
}

using System;

namespace Rpg.Core
{
    // マップをまたぐ参照や、内容・スクリプトへの参照の誤り。どのファイルのどの項目かを持たせ、読み手がファイルの名前を添えて知らせ直せるようにする。
    public sealed class FieldReferenceException : ArgumentException
    {
        public FieldReferenceException()
        {
        }

        public FieldReferenceException(string message)
            : base(message)
        {
        }

        public FieldReferenceException(string message, Exception innerException)
            : base(message, innerException)
        {
        }

        public FieldReferenceException(FieldFile file, string item, string problem)
            : base(FieldFiles.NameOf(file) + " item '" + item + "' " + problem)
        {
            File = file;
            Item = item;
            Problem = problem;
        }

        public FieldFile File { get; }

        public string Item { get; }

        public string Problem { get; }
    }
}

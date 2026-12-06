using System;

namespace Rpg.Core
{
    // ファイルをまたぐ参照の誤り。どのファイルのどの項目かを持たせ、ContentJson が読んだファイルの名前を添えて知らせ直せるようにする。
    public sealed class ContentReferenceException : ArgumentException
    {
        public ContentReferenceException()
        {
        }

        public ContentReferenceException(string message)
            : base(message)
        {
        }

        public ContentReferenceException(string message, Exception innerException)
            : base(message, innerException)
        {
        }

        public ContentReferenceException(ContentFile file, string item, string problem)
            : base(ContentFiles.NameOf(file) + " item '" + item + "' " + problem)
        {
            File = file;
            Item = item;
            Problem = problem;
        }

        public ContentFile File { get; }

        public string Item { get; }

        public string Problem { get; }
    }
}

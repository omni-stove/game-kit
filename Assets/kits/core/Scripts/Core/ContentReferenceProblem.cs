using System;

namespace GameKit.Core
{
    // ファイルをまたぐ参照の誤り。内容の型は自分を読んだファイルの名前 (出どころ) を知らないので、どのファイルのどの項目かだけを持たせ、
    // 読む側が出どころを添えた TuningJsonException に直す。
    public sealed class ContentReferenceProblem : ArgumentException
    {
        public ContentReferenceProblem()
        {
        }

        public ContentReferenceProblem(string message)
            : base(message)
        {
        }

        public ContentReferenceProblem(string message, Exception innerException)
            : base(message, innerException)
        {
        }

        // file は kit が決めるファイルの呼び名 (items・maps など)。
        public ContentReferenceProblem(string file, string item, string problem)
            : base(file + " item '" + item + "' " + problem)
        {
            File = file;
            Item = item;
            Problem = problem;
        }

        public string File { get; }

        public string Item { get; }

        public string Problem { get; }

        // kind は JSON の種類 (rpg items JSON など)、sourceName は File を読んだ出どころ (アセットのパスなど)。
        public TuningJsonException ToTuningJsonException(string kind, string sourceName)
        {
            if (string.IsNullOrEmpty(kind))
            {
                throw new ArgumentException("kind must not be empty", nameof(kind));
            }

            var source = ServerDataJson.SourceOf(sourceName, kind);
            return new TuningJsonException(source, Item, kind + " '" + source + "' item '" + Item + "' is invalid: " + Problem, this);
        }
    }
}

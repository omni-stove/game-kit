using System;
using System.Collections.Generic;

namespace GameKit.Core
{
    // 1 つのファイルを読み、見つからないか読めなければそのファイルだけ fallback に戻す。
    // 調整値の誤りで遊べなくならないよう止めずに続ける。文言は kit ごとに違うので持たず、何が起きたかだけを report に渡す。
    public static class ContentSourceReader
    {
        // report には、Missing なら source.Name を、Rejected なら例外の文を渡す。
        public static T ReadOr<T>(ContentSource source, Func<string, string, T> parse, T fallback, Action<ContentSourceProblem, string> report)
        {
            if (parse == null)
            {
                throw new ArgumentNullException(nameof(parse));
            }

            if (report == null)
            {
                throw new ArgumentNullException(nameof(report));
            }

            if (!source.Found)
            {
                report(ContentSourceProblem.Missing, source.Name);
                return fallback;
            }

            try
            {
                return parse(source.Text, source.Name);
            }
            catch (TuningJsonException e)
            {
                report(ContentSourceProblem.Rejected, e.Message);
                return fallback;
            }
        }

        // 誤りを ContentLog の行にして problems に 1 行ずつ残す (呼ぶ側がログに出す)。tag は行の頭に付ける kit の印 ([Arena] など)。
        public static T ReadOr<T>(ContentSource source, Func<string, string, T> parse, T fallback, string tag, ICollection<string> problems)
        {
            if (tag == null)
            {
                throw new ArgumentNullException(nameof(tag));
            }

            if (problems == null)
            {
                throw new ArgumentNullException(nameof(problems));
            }

            return ReadOr(source, parse, fallback, (problem, detail) => problems.Add(Describe(tag, problem, detail)));
        }

        public static string Describe(string tag, ContentSourceProblem problem, string detail)
        {
            switch (problem)
            {
                case ContentSourceProblem.Missing:
                    return ContentLog.SourceMissing(tag, detail);
                case ContentSourceProblem.Rejected:
                    return ContentLog.SourceRejected(tag, detail);
                default:
                    throw new ArgumentOutOfRangeException(nameof(problem), problem, "problem is not a defined ContentSourceProblem");
            }
        }
    }
}

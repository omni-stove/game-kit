using System;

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
    }
}

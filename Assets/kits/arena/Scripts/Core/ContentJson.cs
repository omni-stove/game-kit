using System;
using System.Collections.Generic;
using GameKit.Core;

namespace Arena.Core
{
    // 4 つの JSON をそれぞれ読み、読めないファイルはそのファイルだけ既定値に戻す。ファイルをまたぐ合わせが取れなければ全部を既定値に戻す。
    // 調整値の誤りで遊べなくならないよう止めずに続け、誤りの場所は problems に 1 行ずつ残す (呼ぶ側がログに出す)。
    public static class ContentJson
    {
        public static Content Read(Source tuning, Source parts, Source robots, Source stages, ICollection<string> problems)
        {
            if (problems == null)
            {
                throw new ArgumentNullException(nameof(problems));
            }

            var spec = ReadOne(tuning, SpecJson.Parse, Spec.Default, problems);
            var partCatalog = ReadOne(parts, PartsJson.Parse, PartCatalog.Default, problems);
            var robotCatalog = ReadOne(robots, (text, name) => RobotsJson.Parse(text, name, partCatalog), RobotCatalog.Default, problems);
            var stageList = ReadOne(stages, StageJson.Parse, StageSpec.Defaults, problems);

            try
            {
                return new Content(spec, partCatalog, robotCatalog, stageList);
            }
            catch (ArgumentException e)
            {
                problems.Add(Log.ContentRejected(e.Message));
                return Content.Default;
            }
        }

        private static T ReadOne<T>(Source source, Func<string, string, T> parse, T fallback, ICollection<string> problems)
        {
            if (!source.Found)
            {
                problems.Add(Log.SourceMissing(source.Name));
                return fallback;
            }

            try
            {
                return parse(source.Text, source.Name);
            }
            catch (TuningJsonException e)
            {
                problems.Add(Log.SourceRejected(e.Message));
                return fallback;
            }
        }
    }
}

using System;
using System.Collections.Generic;
using GameKit.Core;

namespace RailShooter.Core
{
    // tuning.json・paths.json・enemies.json・stages.json をそれぞれ読み、読めないファイルはそのファイルだけ既定値に戻す。
    // ファイルをまたぐ参照 (ステージが引く道筋・敵・ボス) が合わなければ全部を既定値に戻す。
    // 調整値の誤りで遊べなくならないよう止めずに続け、誤りの場所は problems に 1 行ずつ残す (呼ぶ側がログに出す)。
    public static class ContentJson
    {
        public static Content Read(Source tuning, Source paths, Source enemies, Source stages, ICollection<string> problems)
        {
            if (problems == null)
            {
                throw new ArgumentNullException(nameof(problems));
            }

            var spec = ReadOne(tuning, SpecJson.Parse, Spec.Default, problems);
            var pathCatalog = ReadOne(paths, PathJson.Parse, PathCatalog.Default, problems);
            var enemyCatalog = ReadOne(enemies, EnemyJson.Parse, EnemyCatalog.Default, problems);
            var stageCatalog = ReadOne(stages, StageJson.Parse, StageCatalog.Default, problems);

            try
            {
                return new Content(spec, pathCatalog, enemyCatalog, stageCatalog);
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

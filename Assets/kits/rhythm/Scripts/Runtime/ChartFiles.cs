using System;
using System.Collections.Generic;
using GameKit.Core;
using GameKit.Runtime;
using Rhythm.Core;
using UnityEngine;

namespace Rhythm.Runtime
{
    // 曲の譜面を chartId で引いて読む。譜面は曲を選んでから読むので、遊べない譜面は止めずにその曲だけを断り、誤りを problems に 1 行ずつ残す (呼ぶ側がログに出す)。
    public static class ChartFiles
    {
        // charts の行を先に見て、無ければ resourceFolder の下の Charts を読む。
        public static TextAsset Find(IReadOnlyList<LookEntry<TextAsset>> charts, string chartId, string resourceFolder = ResourcePaths.Folder)
        {
            var set = LookEntries.Find(charts, chartId);
            return set != null ? set : Resources.Load<TextAsset>(ResourcePaths.ChartPathIn(resourceFolder, chartId));
        }

        // 遊べる譜面なら Game を作って返し、遊べなければ null を返す。
        public static Game NewGame(Spec spec, SongSpec song, TextAsset asset, ICollection<string> problems, string resourceFolder = ResourcePaths.Folder)
        {
            if (spec == null)
            {
                throw new ArgumentNullException(nameof(spec));
            }

            if (song == null)
            {
                throw new ArgumentNullException(nameof(song));
            }

            if (problems == null)
            {
                throw new ArgumentNullException(nameof(problems));
            }

            if (asset == null)
            {
                problems.Add(Log.ChartMissing(song.Id, song.ChartId, ResourcePaths.ChartPathIn(resourceFolder, song.ChartId)));
                return null;
            }

            Chart chart;
            try
            {
                chart = ChartJson.Parse(asset.text, asset.name);
            }
            catch (TuningJsonException e)
            {
                problems.Add(RhythmLog.ChartRejected(Log.Tag, asset.name, e.Message));
                return null;
            }

            try
            {
                return new Game(spec, chart);
            }
            catch (ArgumentException e)
            {
                problems.Add(Log.ChartUnplayable(song.Id, song.ChartId, e.Message));
                return null;
            }
        }

        public static Game NewGame(Spec spec, SongSpec song, IReadOnlyList<LookEntry<TextAsset>> charts, ICollection<string> problems, string resourceFolder = ResourcePaths.Folder)
        {
            if (song == null)
            {
                throw new ArgumentNullException(nameof(song));
            }

            return NewGame(spec, song, Find(charts, song.ChartId, resourceFolder), problems, resourceFolder);
        }
    }
}

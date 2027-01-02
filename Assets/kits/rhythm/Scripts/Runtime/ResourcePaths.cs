using System;
using System.Collections.Generic;
using GameKit.Runtime;
using Rhythm.Core;
using UnityEngine;

namespace Rhythm.Runtime
{
    // Resources.Load の拡張子を除いたパス。キットの Resources/Rhythm にある JSON を指す。
    // ファイル名を分けて持つのは、ゲームが別のフォルダに同じ名前で置いた JSON を FilesIn・ChartsIn で引けるようにするため。
    public static class ResourcePaths
    {
        public const string Folder = "Rhythm";
        public const string TuningFile = "tuning";
        public const string SongsFile = "songs";
        public const string InputActionsFile = "input";
        public const string SoundsFile = "sounds";
        public const string FeedbackFile = "feedback";
        public const string TouchControlsFile = "touch-controls";
        public const string ChartsFolder = "Charts";
        public const string TuningPath = Folder + "/" + TuningFile;
        public const string SongsPath = Folder + "/" + SongsFile;
        public const string InputActionsPath = Folder + "/" + InputActionsFile;
        public const string SoundsPath = Folder + "/" + SoundsFile;
        public const string FeedbackPath = Folder + "/" + FeedbackFile;
        public const string TouchControlsPath = Folder + "/" + TouchControlsFile;

        // ブートストラップの差し替えの欄に入れる JSON の名前。譜面は曲の数だけあるので、ここに入れず ChartsIn で別に集める。
        public static IReadOnlyList<string> DataFiles { get; } = new[]
        {
            TuningFile, SongsFile, InputActionsFile, SoundsFile, FeedbackFile, TouchControlsFile,
        };

        // どの欄も空の組。空の欄は Play でキットの Resources/Rhythm のファイルを読む。
        // 同じ Resources のパスにゲームの JSON を置かせないのは、同じパスのファイルが 2 つあると Resources.Load がどちらを返すか決まらないため。
        public static DataFileSet NewFiles()
        {
            return new DataFileSet(DataFiles);
        }

        // 見つからないファイルは空の欄のままにし、キットのファイルを読ませる。
        public static DataFileSet FilesIn(string folder)
        {
            return DataFileSet.FromResources(folder, DataFiles);
        }

        // 譜面は songs.json の chartId をファイル名にし、Resources の folder の下の Charts に置く。
        public static string ChartPathIn(string folder, string chartId)
        {
            if (string.IsNullOrWhiteSpace(chartId))
            {
                throw new ArgumentException("the chart id must not be empty", nameof(chartId));
            }

            return KitDataPaths.Folder(folder) + ChartsFolder + "/" + chartId;
        }

        public static string ChartPath(string chartId)
        {
            return ChartPathIn(Folder, chartId);
        }

        // songs の曲の譜面を folder から集め、ブートストラップの Charts の欄に入れる行にする。見つからない譜面は行を作らず、キットの譜面を読ませる。
        public static List<LookEntry<TextAsset>> ChartsIn(string folder, SongCatalog songs)
        {
            if (songs == null)
            {
                throw new ArgumentNullException(nameof(songs));
            }

            var entries = new List<LookEntry<TextAsset>>();
            var seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (var song in songs.Songs)
            {
                if (!seen.Add(song.ChartId))
                {
                    continue;
                }

                var asset = Resources.Load<TextAsset>(ChartPathIn(folder, song.ChartId));
                if (asset != null)
                {
                    entries.Add(new LookEntry<TextAsset>(song.ChartId, asset));
                }
            }

            return entries;
        }
    }
}

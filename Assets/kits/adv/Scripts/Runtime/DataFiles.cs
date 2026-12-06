using System;
using Adv.Core;
using UnityEngine;

namespace Adv.Runtime
{
    // ブートストラップが読む事件の 5 つの JSON と入力の定義の組。シーンビルダーがキットの外 (ゲームやサンプル) の JSON を 1 度に渡せるようにするため。
    // 空の欄は Resources/Adv のファイルで埋める (WithResources)。
    public readonly struct DataFiles
    {
        public DataFiles(TextAsset characters, TextAsset places, TextAsset evidence, TextAsset scripts, TextAsset chapters, TextAsset inputActions)
        {
            Characters = characters;
            Places = places;
            Evidence = evidence;
            Scripts = scripts;
            Chapters = chapters;
            InputActions = inputActions;
        }

        public TextAsset Characters { get; }

        public TextAsset Places { get; }

        public TextAsset Evidence { get; }

        public TextAsset Scripts { get; }

        public TextAsset Chapters { get; }

        public TextAsset InputActions { get; }

        // folder は Resources の下のフォルダ (拡張子とファイル名を除く)。無いファイルの欄は空のまま返す。
        public static DataFiles FromResources(string folder)
        {
            return new DataFiles(
                Resources.Load<TextAsset>(CaseFiles.PathIn(folder, CaseFiles.CharactersFile)),
                Resources.Load<TextAsset>(CaseFiles.PathIn(folder, CaseFiles.PlacesFile)),
                Resources.Load<TextAsset>(CaseFiles.PathIn(folder, CaseFiles.EvidenceFile)),
                Resources.Load<TextAsset>(CaseFiles.PathIn(folder, CaseFiles.ScriptsFile)),
                Resources.Load<TextAsset>(CaseFiles.PathIn(folder, CaseFiles.ChaptersFile)),
                Resources.Load<TextAsset>(CaseFiles.PathIn(folder, ResourcePaths.InputActionsFile)));
        }

        // ゲームが一部のファイルだけを替えたとき、残りを Resources/Adv のもので遊べるようにする。Play の Awake と同じ埋め方。
        public DataFiles WithResources()
        {
            var found = FromResources(ResourcePaths.Folder);
            return new DataFiles(
                Or(Characters, found.Characters),
                Or(Places, found.Places),
                Or(Evidence, found.Evidence),
                Or(Scripts, found.Scripts),
                Or(Chapters, found.Chapters),
                Or(InputActions, found.InputActions));
        }

        // file は CaseFiles の事件のファイル名。CaseContentJson.Read に渡す読み口で、欄が空なら null を返す。
        public TextAsset Case(string file)
        {
            switch (file)
            {
                case CaseFiles.CharactersFile:
                    return Characters;
                case CaseFiles.PlacesFile:
                    return Places;
                case CaseFiles.EvidenceFile:
                    return Evidence;
                case CaseFiles.ScriptsFile:
                    return Scripts;
                case CaseFiles.ChaptersFile:
                    return Chapters;
                default:
                    throw new ArgumentException("'" + file + "' is not one of the case files", nameof(file));
            }
        }

        private static TextAsset Or(TextAsset asset, TextAsset found)
        {
            return asset != null ? asset : found;
        }
    }
}

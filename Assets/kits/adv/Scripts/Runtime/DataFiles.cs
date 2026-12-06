using System;
using Adv.Core;
using UnityEngine;

namespace Adv.Runtime
{
    // ブートストラップが読む事件の 5 つの JSON・入力の定義・文の表・セーブスロットの数の組。シーンビルダーがキットの外 (ゲームやサンプル) の JSON を 1 度に渡せるようにするため。
    // 空の欄は Resources/Adv のファイルで埋める (WithResources)。
    public readonly struct DataFiles
    {
        public DataFiles(
            TextAsset characters,
            TextAsset places,
            TextAsset evidence,
            TextAsset scripts,
            TextAsset chapters,
            TextAsset inputActions,
            TextAsset strings = null,
            TextAsset saveSlots = null)
        {
            Characters = characters;
            Places = places;
            Evidence = evidence;
            Scripts = scripts;
            Chapters = chapters;
            InputActions = inputActions;
            Strings = strings;
            SaveSlots = saveSlots;
        }

        public TextAsset Characters { get; }

        public TextAsset Places { get; }

        public TextAsset Evidence { get; }

        public TextAsset Scripts { get; }

        public TextAsset Chapters { get; }

        public TextAsset InputActions { get; }

        // 台詞・名前・画面の文の表 (キーと文の平たい JSON)。ゲームが Bootstrap.Use(TextLookup) で表を渡せば読まない。
        public TextAsset Strings { get; }

        // セーブスロットの数と名前の前置き。事件ごとに前置きを分け、別の事件の保存を読み込まないようにする。
        public TextAsset SaveSlots { get; }

        // folder は Resources の下のフォルダ (拡張子とファイル名を除く)。無いファイルの欄は空のまま返す。
        public static DataFiles FromResources(string folder)
        {
            return new DataFiles(
                Resources.Load<TextAsset>(CaseFiles.PathIn(folder, CaseFiles.CharactersFile)),
                Resources.Load<TextAsset>(CaseFiles.PathIn(folder, CaseFiles.PlacesFile)),
                Resources.Load<TextAsset>(CaseFiles.PathIn(folder, CaseFiles.EvidenceFile)),
                Resources.Load<TextAsset>(CaseFiles.PathIn(folder, CaseFiles.ScriptsFile)),
                Resources.Load<TextAsset>(CaseFiles.PathIn(folder, CaseFiles.ChaptersFile)),
                Resources.Load<TextAsset>(CaseFiles.PathIn(folder, ResourcePaths.InputActionsFile)),
                Resources.Load<TextAsset>(CaseFiles.PathIn(folder, ResourcePaths.StringsFile)),
                Resources.Load<TextAsset>(CaseFiles.PathIn(folder, ResourcePaths.SaveSlotsFile)));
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
                Or(InputActions, found.InputActions),
                Or(Strings, found.Strings),
                Or(SaveSlots, found.SaveSlots));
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

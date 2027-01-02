using System;
using System.Collections.Generic;
using Adv.Core;
using GameKit.Runtime;

namespace Adv.Runtime
{
    // Resources.Load の拡張子を除いたパス。事件の JSON と同じ Resources/Adv にある入力の定義・文の表・セーブスロットの数・効果音・手触り・タッチ操作を指す。
    public static class ResourcePaths
    {
        public const string Folder = CaseFiles.Folder;
        public const string InputActionsFile = "input";
        public const string StringsFile = "strings";
        public const string SaveSlotsFile = "save-slots";
        public const string SoundsFile = "sounds";
        public const string FeedbackFile = "feedback";
        public const string TouchControlsFile = "touch-controls";

        public const string InputActionsPath = Folder + "/" + InputActionsFile;
        public const string StringsPath = Folder + "/" + StringsFile;
        public const string SaveSlotsPath = Folder + "/" + SaveSlotsFile;
        public const string SoundsPath = Folder + "/" + SoundsFile;
        public const string FeedbackPath = Folder + "/" + FeedbackFile;
        public const string TouchControlsPath = Folder + "/" + TouchControlsFile;

        // ブートストラップが読む JSON の組。事件の 5 つと、入力の定義・文の表・セーブスロットの数・効果音・手触り・タッチ操作。
        public static readonly IReadOnlyList<string> DataFileNames = Array.AsReadOnly(new[]
        {
            CaseFiles.CharactersFile, CaseFiles.PlacesFile, CaseFiles.EvidenceFile, CaseFiles.ScriptsFile, CaseFiles.ChaptersFile,
            InputActionsFile, StringsFile, SaveSlotsFile, SoundsFile, FeedbackFile, TouchControlsFile,
        });

        // folder は Resources の下のフォルダ。無いファイルの欄は空のまま返す。
        public static DataFileSet DataFilesIn(string folder)
        {
            return DataFileSet.FromResources(folder, DataFileNames);
        }

        // 欄の名前をキットの組にそろえ、空の欄を Resources/Adv のファイルで埋める。Play の Awake とシーンビルダーで埋め方を食い違わせないため。
        // data が null なら、すべて Resources/Adv のファイルを使う。
        public static DataFileSet WithKitFiles(DataFileSet data)
        {
            return new DataFileSet(DataFileNames).Or(data).WithResources(Folder);
        }

        // 誤りに添える名前は、どのフォルダから読んでも Resources/Adv のファイルの名前にする。以前から [Adv] のログにこの名前を出してきたため。
        public static string CaseSourceName(string file)
        {
            return KitDataPaths.PathIn(Folder, file) + KitDataPaths.JsonExtension;
        }
    }
}

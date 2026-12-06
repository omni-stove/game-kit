using System;
using System.Collections.Generic;
using System.Globalization;
using GameKit.Core;

namespace Adv.Core
{
    // Resources/Adv の各ファイルを読み、事件を組み立てる。事件には既定の中身が無いので、誤りは既定値に戻さず
    // ファイル名と項目の場所を添えた TuningJsonException で断る。
    public static class CaseContentJson
    {
        // readText は Resources のパス (拡張子なし) を受け取り、中身を返す。見つからなければ null を返す。
        public static CaseContent Read(
            Func<string, string> readText,
            string folder = CaseFiles.Folder,
            StageTypeSet stageTypes = null,
            StoryCommandSet commands = null,
            StoryFlagRules rules = null)
        {
            if (readText == null)
            {
                throw new ArgumentNullException(nameof(readText));
            }

            var commandSet = commands ?? StoryCommandSet.Default;
            var flagRules = rules ?? StoryFlagRules.Default;

            var characters = ReadFile(readText, folder, CaseFiles.CharactersFile, CharacterJson.Parse);
            var places = ReadFile(readText, folder, CaseFiles.PlacesFile, PlaceJson.Parse);
            var evidence = ReadFile(readText, folder, CaseFiles.EvidenceFile, EvidenceJson.Parse);
            var scriptsSource = CaseFiles.SourceName(CaseFiles.PathIn(folder, CaseFiles.ScriptsFile));
            var scripts = ReadFile(readText, folder, CaseFiles.ScriptsFile, (text, source) => StoryScriptJson.Parse(text, source, commandSet, flagRules));

            var known = new HashSet<string>(StringComparer.Ordinal);
            foreach (var piece in evidence)
            {
                known.Add(piece.Id);
            }

            if (CaseCatalog.TryFindUnknownEvidence(scripts, known.Contains, out var scriptIndex, out var commandIndex, out var evidenceId))
            {
                var item = StoryScriptJson.ScriptsItem + "[" + scriptIndex.ToString(CultureInfo.InvariantCulture) + "]."
                    + StoryScriptJson.CommandsItem + "[" + commandIndex.ToString(CultureInfo.InvariantCulture) + "]."
                    + StoryCommands.ItemIdItem;
                throw new TuningJsonException(
                    scriptsSource,
                    item,
                    "story script JSON '" + scriptsSource + "' item '" + item + "' names the evidence '" + evidenceId + "', which is not in '"
                    + CaseFiles.SourceName(CaseFiles.PathIn(folder, CaseFiles.EvidenceFile)) + "'");
            }

            var catalog = new CaseCatalog(characters, places, evidence, scripts, commandSet, flagRules);
            var types = stageTypes ?? StageTypeSet.Default;
            var chapters = ReadFile(readText, folder, CaseFiles.ChaptersFile, (text, source) => ChapterJson.Parse(text, source, catalog, types));
            return new CaseContent(catalog, chapters, types);
        }

        private static T ReadFile<T>(Func<string, string> readText, string folder, string file, Func<string, string, T> parse)
        {
            var path = CaseFiles.PathIn(folder, file);
            var source = CaseFiles.SourceName(path);
            var text = readText(path);
            if (text == null)
            {
                throw new TuningJsonException(source, null, "'" + source + "' was not found; an adventure needs every file under Resources/" + folder);
            }

            return parse(text, source);
        }
    }
}

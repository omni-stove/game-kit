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
        // load は CaseFiles のファイル名を受け取り、中身と誤りに添える名前を返す。見つからなければ中身の無い ContentSource を返す。
        // folder は見つからないファイルの誤りの文で、ファイルを置く Resources の下のフォルダとして示す。
        public static CaseContent Read(
            Func<string, ContentSource> load,
            string folder = CaseFiles.Folder,
            StoryTypeSet<IStageType> stageTypes = null,
            StoryCommandSet commands = null,
            StoryFlagRules rules = null)
        {
            if (load == null)
            {
                throw new ArgumentNullException(nameof(load));
            }

            var commandSet = commands ?? StoryCommandSet.Default;
            var flagRules = rules ?? StoryFlagRules.Default;

            var characters = ReadFile(load, folder, CaseFiles.CharactersFile, CharacterJson.Parse, out var charactersSource);
            var places = ReadFile(load, folder, CaseFiles.PlacesFile, PlaceJson.Parse, out _);
            var evidence = ReadFile(load, folder, CaseFiles.EvidenceFile, EvidenceJson.Parse, out var evidenceSource);
            var scripts = ReadFile(
                load, folder, CaseFiles.ScriptsFile, (text, source) => StoryScriptJson.Parse(text, source, commandSet, flagRules), out var scriptsSource);

            var known = new HashSet<string>(StringComparer.Ordinal);
            foreach (var piece in evidence)
            {
                known.Add(piece.Id);
            }

            if (CaseCatalog.TryFindUnknownEvidence(scripts, known.Contains, out var scriptIndex, out var commandIndex, out var evidenceId))
            {
                var item = CommandItem(scriptIndex, commandIndex, StoryCommands.ItemIdItem);
                throw new TuningJsonException(
                    scriptsSource,
                    item,
                    "story script JSON '" + scriptsSource + "' item '" + item + "' names the evidence '" + evidenceId + "', which is not in '"
                    + evidenceSource + "'");
            }

            var people = new HashSet<string>(StringComparer.Ordinal);
            foreach (var character in characters)
            {
                people.Add(character.Id);
            }

            if (CaseCatalog.TryFindUnknownSpeaker(scripts, people.Contains, out scriptIndex, out commandIndex, out var speakerId))
            {
                var item = CommandItem(scriptIndex, commandIndex, StoryCommands.SpeakerIdItem);
                throw new TuningJsonException(
                    scriptsSource,
                    item,
                    "story script JSON '" + scriptsSource + "' item '" + item + "' names the speaker '" + speakerId + "', which is not in '"
                    + charactersSource + "'");
            }

            var catalog = new CaseCatalog(characters, places, evidence, scripts, commandSet, flagRules);
            var types = stageTypes ?? StageTypeSets.Default;
            var chapters = ReadFile(load, folder, CaseFiles.ChaptersFile, (text, source) => ChapterJson.Parse(text, source, catalog, types), out _);
            return new CaseContent(catalog, chapters, types);
        }

        private static string CommandItem(int scriptIndex, int commandIndex, string name)
        {
            return StoryScriptJson.ScriptsItem + "[" + scriptIndex.ToString(CultureInfo.InvariantCulture) + "]."
                + StoryScriptJson.CommandsItem + "[" + commandIndex.ToString(CultureInfo.InvariantCulture) + "]." + name;
        }

        private static T ReadFile<T>(Func<string, ContentSource> load, string folder, string file, Func<string, string, T> parse, out string sourceName)
        {
            var source = load(file);
            sourceName = source.Name;
            if (!source.Found)
            {
                throw new TuningJsonException(sourceName, null, "'" + sourceName + "' was not found; an adventure needs every file under Resources/" + folder);
            }

            return parse(source.Text, sourceName);
        }
    }
}

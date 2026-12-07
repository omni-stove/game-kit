using System;
using System.Collections.Generic;
using System.Globalization;
using GameKit.Core;

namespace Adv.Core
{
    // 章の段階が指す先 (人物・場所・証拠品・スクリプト) をまとめる。章より先に読み、段階の種類がこれで参照を確かめる。
    public sealed class CaseCatalog
    {
        private readonly IdTable<CharacterSpec> _characters;
        private readonly IdTable<PlaceSpec> _places;
        private readonly IdTable<EvidenceSpec> _evidence;

        public CaseCatalog(
            IReadOnlyList<CharacterSpec> characters,
            IReadOnlyList<PlaceSpec> places,
            IReadOnlyList<EvidenceSpec> evidence,
            StoryScriptSpec scripts,
            StoryCommandSet commands = null,
            StoryFlagRules rules = null)
        {
            _characters = new IdTable<CharacterSpec>(characters ?? throw new ArgumentNullException(nameof(characters)), c => c.Id, nameof(characters), true);
            _places = new IdTable<PlaceSpec>(places ?? throw new ArgumentNullException(nameof(places)), p => p.Id, nameof(places), true);
            _evidence = new IdTable<EvidenceSpec>(evidence ?? throw new ArgumentNullException(nameof(evidence)), e => e.Id, nameof(evidence), true);
            Scripts = scripts ?? throw new ArgumentNullException(nameof(scripts));
            Commands = commands ?? StoryCommandSet.Default;
            Rules = rules ?? StoryFlagRules.Default;

            // ノベルの段階は証拠品を持ち物として渡すので、授受の命令もここで通しておく。
            foreach (var script in Scripts.Scripts)
            {
                Commands.Check(script, Rules, true);
            }

            if (TryFindUnknownEvidence(Scripts, HasEvidence, out var scriptIndex, out var commandIndex, out var evidenceId))
            {
                throw new ArgumentException(
                    "script '" + Scripts.Scripts[scriptIndex].Id + "' command " + commandIndex.ToString(CultureInfo.InvariantCulture) + " gives or takes the unknown evidence '" + evidenceId + "'",
                    nameof(scripts));
            }

            if (TryFindUnknownSpeaker(Scripts, id => _characters.Contains(id), out scriptIndex, out commandIndex, out var speakerId))
            {
                throw new ArgumentException(
                    "script '" + Scripts.Scripts[scriptIndex].Id + "' command " + commandIndex.ToString(CultureInfo.InvariantCulture) + " is spoken by the unknown character '" + speakerId + "'",
                    nameof(scripts));
            }
        }

        public IReadOnlyList<CharacterSpec> Characters => _characters.Items;

        public IReadOnlyList<PlaceSpec> Places => _places.Items;

        public IReadOnlyList<EvidenceSpec> Evidence => _evidence.Items;

        public StoryScriptSpec Scripts { get; }

        // スクリプトを読んだときと走らせるときで命令の種類とフラグのキーがずれないよう、ここで 1 つに決める。
        public StoryCommandSet Commands { get; }

        public StoryFlagRules Rules { get; }

        // 無ければ null
        public CharacterSpec FindCharacter(string id)
        {
            return _characters.TryFind(id, out var character) ? character : null;
        }

        public PlaceSpec FindPlace(string id)
        {
            return _places.TryFind(id, out var place) ? place : null;
        }

        public EvidenceSpec FindEvidence(string id)
        {
            return _evidence.TryFind(id, out var piece) ? piece : null;
        }

        public bool HasEvidence(string id)
        {
            return _evidence.Contains(id);
        }

        // 授受の命令の持ち物はこのキットでは証拠品なので、知らない Id を渡す命令を探す。
        // 見つけた位置を返すのは、JSON から読んだときにファイルの中の場所を添えて断るため。
        public static bool TryFindUnknownEvidence(
            StoryScriptSpec scripts, Func<string, bool> isKnown, out int scriptIndex, out int commandIndex, out string evidenceId)
        {
            if (scripts == null)
            {
                throw new ArgumentNullException(nameof(scripts));
            }

            if (isKnown == null)
            {
                throw new ArgumentNullException(nameof(isKnown));
            }

            for (var s = 0; s < scripts.Scripts.Count; s++)
            {
                var commands = scripts.Scripts[s].Commands;
                for (var c = 0; c < commands.Count; c++)
                {
                    if (commands[c].Data is StoryItemChange change && !isKnown(change.ItemId))
                    {
                        scriptIndex = s;
                        commandIndex = c;
                        evidenceId = change.ItemId;
                        return true;
                    }
                }
            }

            scriptIndex = -1;
            commandIndex = -1;
            evidenceId = null;
            return false;
        }

        // 話者の Id を書き違えると立ち絵が黙って出なくなるので、人物に無い Id を書いた台詞を探す。
        public static bool TryFindUnknownSpeaker(
            StoryScriptSpec scripts, Func<string, bool> isKnown, out int scriptIndex, out int commandIndex, out string speakerId)
        {
            if (scripts == null)
            {
                throw new ArgumentNullException(nameof(scripts));
            }

            if (isKnown == null)
            {
                throw new ArgumentNullException(nameof(isKnown));
            }

            for (var s = 0; s < scripts.Scripts.Count; s++)
            {
                var commands = scripts.Scripts[s].Commands;
                for (var c = 0; c < commands.Count; c++)
                {
                    if (commands[c].Data is StoryLine line && line.SpeakerId.Length > 0 && !isKnown(line.SpeakerId))
                    {
                        scriptIndex = s;
                        commandIndex = c;
                        speakerId = line.SpeakerId;
                        return true;
                    }
                }
            }

            scriptIndex = -1;
            commandIndex = -1;
            speakerId = null;
            return false;
        }
    }
}

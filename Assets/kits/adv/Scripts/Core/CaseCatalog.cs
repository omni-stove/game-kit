using System;
using System.Collections.Generic;
using System.Globalization;
using GameKit.Core;

namespace Adv.Core
{
    // 章の段階が指す先 (人物・場所・証拠品・スクリプト) をまとめる。章より先に読み、段階の種類がこれで参照を確かめる。
    public sealed class CaseCatalog
    {
        public CaseCatalog(
            IReadOnlyList<CharacterSpec> characters,
            IReadOnlyList<PlaceSpec> places,
            IReadOnlyList<EvidenceSpec> evidence,
            StoryScriptSpec scripts,
            StoryCommandSet commands = null,
            StoryFlagRules rules = null)
        {
            Characters = Array.AsReadOnly(SpecLists.UniqueById(characters ?? throw new ArgumentNullException(nameof(characters)), c => c.Id, nameof(characters)));
            Places = Array.AsReadOnly(SpecLists.UniqueById(places ?? throw new ArgumentNullException(nameof(places)), p => p.Id, nameof(places)));
            Evidence = Array.AsReadOnly(SpecLists.UniqueById(evidence ?? throw new ArgumentNullException(nameof(evidence)), e => e.Id, nameof(evidence)));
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
        }

        public IReadOnlyList<CharacterSpec> Characters { get; }

        public IReadOnlyList<PlaceSpec> Places { get; }

        public IReadOnlyList<EvidenceSpec> Evidence { get; }

        public StoryScriptSpec Scripts { get; }

        // スクリプトを読んだときと走らせるときで命令の種類とフラグのキーがずれないよう、ここで 1 つに決める。
        public StoryCommandSet Commands { get; }

        public StoryFlagRules Rules { get; }

        public CharacterSpec FindCharacter(string id)
        {
            return SpecLists.FindById(Characters, c => c.Id, id);
        }

        public PlaceSpec FindPlace(string id)
        {
            return SpecLists.FindById(Places, p => p.Id, id);
        }

        public EvidenceSpec FindEvidence(string id)
        {
            return SpecLists.FindById(Evidence, e => e.Id, id);
        }

        public bool HasEvidence(string id)
        {
            return FindEvidence(id) != null;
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
    }
}

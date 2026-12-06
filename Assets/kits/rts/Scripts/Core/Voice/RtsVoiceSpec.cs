using System;
using System.Collections.Generic;
using GameKit.Core;

namespace Rts.Core
{
    // 声の命令の調整値。班・言語ごとの文法と読み・ユニットの返事の文言キーと間隔を持つ。
    // 既定値は言語を持たない。文法は Resources/Rts/voice.json に書き、無ければ声の命令を聞かずに遊べるようにするため。
    public sealed class RtsVoiceSpec
    {
        public const string AlphaId = "alpha";
        public const string BravoId = "bravo";
        public const string CharlieId = "charlie";
        public const string DeltaId = "delta";

        public const int DefaultMaxCount = 10;
        public const float DefaultReplyGapSeconds = 2f;
        public const float DefaultAlertRepeatSeconds = 10f;
        public const string DefaultAcceptedKey = "rts.voice.reply.accepted";
        public const string DefaultArrivedKey = "rts.voice.reply.arrived";
        public const string DefaultUnderAttackKey = "rts.voice.reply.underAttack";
        public const string DefaultRefusedKeyPrefix = "rts.voice.reply.refused.";
        public const string DefaultCommanderKey = "rts.voice.speaker.commander";

        // 静的な値は書いた順に作られるので、既定の一覧を Default より前に置く。
        private static readonly SquadSpec[] _defaultSquads =
        {
            new SquadSpec(AlphaId, 1, "rts.squad.alpha"),
            new SquadSpec(BravoId, 2, "rts.squad.bravo"),
            new SquadSpec(CharlieId, 3, "rts.squad.charlie"),
            new SquadSpec(DeltaId, 4, "rts.squad.delta"),
        };

        public RtsVoiceSpec(
            IReadOnlyList<SquadSpec> squads = null,
            IReadOnlyList<RtsVoiceLanguage> languages = null,
            int maxCount = DefaultMaxCount,
            float replyGapSeconds = DefaultReplyGapSeconds,
            float alertRepeatSeconds = DefaultAlertRepeatSeconds,
            string acceptedKey = DefaultAcceptedKey,
            string arrivedKey = DefaultArrivedKey,
            string underAttackKey = DefaultUnderAttackKey,
            string refusedKeyPrefix = DefaultRefusedKeyPrefix,
            string commanderKey = DefaultCommanderKey)
        {
            var squadList = SpecLists.UniqueById(squads ?? _defaultSquads, squad => squad.Id, nameof(squads));
            if (squadList.Length == 0)
            {
                throw new ArgumentException(nameof(squads) + " must list at least one squad", nameof(squads));
            }

            var numbers = new HashSet<int>();
            foreach (var squad in squadList)
            {
                if (!numbers.Add(squad.Number))
                {
                    throw new ArgumentException(nameof(squads) + ": the squad '" + squad.Id + "' uses the number " + squad.Number + ", as another squad does", nameof(squads));
                }
            }

            Squads = Array.AsReadOnly(squadList);

            var languageList = new List<RtsVoiceLanguage>();
            var codes = new HashSet<string>(StringComparer.Ordinal);
            foreach (var language in languages ?? Array.Empty<RtsVoiceLanguage>())
            {
                if (language == null)
                {
                    throw new ArgumentException(nameof(languages) + " must not contain null", nameof(languages));
                }

                if (!codes.Add(language.Language.Code))
                {
                    throw new ArgumentException(nameof(languages) + " lists the language '" + language.Language.Code + "' twice", nameof(languages));
                }

                foreach (var candidate in language.Squads)
                {
                    if (SpecLists.FindById(squadList, squad => squad.Id, candidate.Id) == null)
                    {
                        throw new ArgumentException(
                            nameof(languages) + ": the language '" + language.Language.Code + "' reads the squad '" + candidate.Id + "', which is not in squads", nameof(languages));
                    }
                }

                languageList.Add(language);
            }

            Languages = languageList.AsReadOnly();
            MaxCount = SpecGuard.AtLeast(maxCount, 1, nameof(maxCount));
            ReplyGapSeconds = SpecGuard.NonNegativeFinite(replyGapSeconds, nameof(replyGapSeconds));
            AlertRepeatSeconds = SpecGuard.NonNegativeFinite(alertRepeatSeconds, nameof(alertRepeatSeconds));
            AcceptedKey = Key(acceptedKey, nameof(acceptedKey));
            ArrivedKey = Key(arrivedKey, nameof(arrivedKey));
            UnderAttackKey = Key(underAttackKey, nameof(underAttackKey));
            RefusedKeyPrefix = Key(refusedKeyPrefix, nameof(refusedKeyPrefix));
            CommanderKey = Key(commanderKey, nameof(commanderKey));
        }

        public static RtsVoiceSpec Default { get; } = new RtsVoiceSpec();

        public IReadOnlyList<SquadSpec> Squads { get; }

        public IReadOnlyList<RtsVoiceLanguage> Languages { get; }

        // 1 度の声で作れと頼める数の上限。数の枠の候補を 1 からこの数まで登録する。
        public int MaxCount { get; }

        // 着いた・攻撃されているの返事を、前の返事からこの秒数が経つまで出さない。命令への受けた・できないの返事は待たせない。
        public float ReplyGapSeconds { get; }

        // 同じ班が攻撃されていると言ってから、もう一度言うまでの秒数。
        public float AlertRepeatSeconds { get; }

        public string AcceptedKey { get; }

        public string ArrivedKey { get; }

        public string UnderAttackKey { get; }

        // できないと返すときの文言キーは、これに断った理由 (VoiceOrderRefusals.KeyOf) を付けたもの。
        public string RefusedKeyPrefix { get; }

        // 全軍への命令に返す話し手と、文の聞き取りに失敗したときの話し手の文言キー。
        public string CommanderKey { get; }

        public RtsVoiceLanguage FindLanguage(GameLanguage language)
        {
            foreach (var each in Languages)
            {
                if (each.Language.Equals(language))
                {
                    return each;
                }
            }

            return null;
        }

        public SquadSpec FindSquad(string squadId)
        {
            return SpecLists.FindById(Squads, squad => squad.Id, squadId);
        }

        private static string Key(string key, string paramName)
        {
            if (string.IsNullOrWhiteSpace(key))
            {
                throw new ArgumentException(paramName + " must not be empty", paramName);
            }

            return key.Trim();
        }
    }
}

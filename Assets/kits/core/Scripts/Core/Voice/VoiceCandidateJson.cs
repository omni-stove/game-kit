using System;
using System.Collections.Generic;

namespace GameKit.Core
{
    // 枠に入る候補の読みと別名を JSON から読む。候補の並びを自分の JSON に書くゲームと、LLM への要求が同じ項目名で書けるように置く。
    public static class VoiceCandidateJson
    {
        public const string IdItem = "id";
        public const string ReadingItem = "reading";
        public const string AliasesItem = "aliases";

        // Id をゲームが決める候補 (全軍や「さっきの」など) の項目。
        public static IReadOnlyList<string> ItemNames { get; } = new[] { ReadingItem, AliasesItem };

        // Id も書く候補の項目。
        public static IReadOnlyList<string> ItemNamesWithId { get; } = new[] { IdItem, ReadingItem, AliasesItem };

        // Id は呼ぶ側が決め、読みと別名だけを entry から読む。
        public static VoiceCandidate Read(ServerDataJson.Fields entry, string id)
        {
            if (entry == null)
            {
                throw new ArgumentNullException(nameof(entry));
            }

            var reading = SpecJsonReader.RequireText(entry, ReadingItem);
            var aliases = SpecJsonReader.ReadStrings(entry, AliasesItem);
            return SpecJsonReader.Build(entry, ItemNames, () => new VoiceCandidate(id, reading, aliases));
        }

        // Id も idItem の項目から読む。
        public static VoiceCandidate ReadWithId(ServerDataJson.Fields entry, string idItem = IdItem)
        {
            if (entry == null)
            {
                throw new ArgumentNullException(nameof(entry));
            }

            if (string.IsNullOrEmpty(idItem))
            {
                throw new ArgumentException(nameof(idItem) + " must not be empty", nameof(idItem));
            }

            var id = SpecJsonReader.RequireText(entry, idItem);
            var reading = SpecJsonReader.RequireText(entry, ReadingItem);
            var aliases = SpecJsonReader.ReadStrings(entry, AliasesItem);
            return SpecJsonReader.Build(entry, new[] { idItem, ReadingItem, AliasesItem }, () =>
            {
                // VoiceCandidate は ParamName "id" で断るので、idItem が別名でも項目の場所で断れるよう先に idItem の名で確かめる。
                SpecLists.Id(id, idItem);
                return new VoiceCandidate(id, reading, aliases);
            });
        }
    }
}

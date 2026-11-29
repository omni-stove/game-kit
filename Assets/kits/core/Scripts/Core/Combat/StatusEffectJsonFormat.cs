using System;
using System.Collections.Generic;

namespace GameKit.Core
{
    // キットごとに、すでに書かれたデータの書き方 (種類の項目名・種類を省けるか・毎回のダメージを省けるか) が違うので、読み手は同じまま書き方だけを選ばせる。
    public sealed class StatusEffectJsonFormat
    {
        // Default より先に置く。静的な欄は書いた順に作られ、Default を作るときにこれを使うため。
        private static readonly string[] _otherItems =
        {
            StatusEffectJson.DurationSecondsItem, StatusEffectJson.TickSecondsItem, StatusEffectJson.DamagePerTickItem, StatusEffectJson.VisualIdItem,
        };

        public StatusEffectJsonFormat(string kindItem, string defaultKindId, bool requiresDamagePerTick)
        {
            if (string.IsNullOrWhiteSpace(kindItem))
            {
                throw new ArgumentException("kindItem must not be empty", nameof(kindItem));
            }

            KindItem = kindItem.Trim();
            foreach (var item in _otherItems)
            {
                if (string.Equals(item, KindItem, StringComparison.Ordinal))
                {
                    throw new ArgumentException("kindItem must not be the same as '" + item + "'", nameof(kindItem));
                }
            }

            DefaultKindId = SpecGuard.ReferenceId(defaultKindId);
            RequiresDamagePerTick = requiresDamagePerTick;
            var names = new string[_otherItems.Length + 1];
            names[0] = KindItem;
            _otherItems.CopyTo(names, 1);
            ItemNames = names;
        }

        // 種類は必ず書かせ、毎回のダメージは省けば 0 にする。
        public static StatusEffectJsonFormat Default { get; } = new StatusEffectJsonFormat(StatusEffectJson.KindIdItem, null, false);

        public string KindItem { get; }

        // 空なら種類を省けない。空でなければ、省いた・空にした種類をこの種類として読む。
        public string DefaultKindId { get; }

        public bool RequiresDamagePerTick { get; }

        public IReadOnlyList<string> ItemNames { get; }
    }
}

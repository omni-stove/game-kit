using System;
using System.Collections.Generic;
using GameKit.Core;

namespace Rts.Core
{
    // 負けの条件の 1 つ。kind は DefeatKinds に登録した種類の Id で、ids はその種類が使うユニットや建物の種類の Id。
    // 条件ごとに型を分けた欄にしないのは、ゲームが足す種類のためにこのファイルの読み手を書き換えずに済ませるため。
    public sealed class DefeatSpec
    {
        public DefeatSpec(string kind, IReadOnlyList<string> ids = null)
        {
            Kind = SpecLists.Id(kind, nameof(kind));
            var list = new List<string>();
            foreach (var id in ids ?? Array.Empty<string>())
            {
                list.Add(SpecLists.Id(id, nameof(ids)));
            }

            Ids = list.AsReadOnly();
        }

        public string Kind { get; }

        public IReadOnlyList<string> Ids { get; }
    }
}

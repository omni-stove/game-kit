using System.Collections.Generic;

namespace GameKit.Core
{
    public interface ICampaignSavePartFormat<out TPart>
        where TPart : class, ICampaignSavePart
    {
        IReadOnlyList<string> Keys { get; }

        // 版を渡すのは、部品の項目が版によって違っても前の版のセーブを読めるようにするため。
        TPart Read(IReadOnlyDictionary<string, object> root, int version);
    }
}

using System;
using System.Collections.Generic;

namespace GameKit.Core
{
    // 割り当ての読み書きは Input System にあって Core から触れないので、メニューが使う働きだけを分ける。Runtime の PlayerBindings が実装する。
    public interface ISettingsMenuBindings
    {
        IReadOnlyList<RebindSlot> RebindSlots { get; }

        // 待ち始めたら true を返し、待ち終えたとき (取り消しも) に finished を 1 度呼ぶ。
        bool StartRebind(RebindSlot slot, Action<RebindResult> finished);

        void CancelRebind();

        void ResetAll();

        IReadOnlyList<BindingConflict> FindConflicts(RebindSlot slot);
    }
}

using System;

namespace GameKit.Core
{
    // 呼び戻しは呼んだその場でも後のフレームでも返してよい。所有権の問い合わせが非同期のプラットフォームと同期のプラットフォームを同じ形で受けるため。
    public interface IPlatformOwnership
    {
        // 1 つ目は持っているか、2 つ目は確かめられなかった理由 (確かめられたら null)。理由があるときの 1 つ目は false。
        void Check(string productId, Action<bool, string> done);
    }
}

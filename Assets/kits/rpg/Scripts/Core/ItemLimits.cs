using System;
using GameKit.Core;

namespace Rpg.Core
{
    internal static class ItemLimits
    {
        // core の ItemSpec が後で同じ値を断るが、そのときは道具の一覧のどこかを示せないので、ここで項目名を付けて断る。
        public static int MaxStack(int maxStack, string paramName)
        {
            if (maxStack < 1 || maxStack > ItemSpec.MaxStackLimit)
            {
                throw new ArgumentOutOfRangeException(paramName, maxStack, paramName + " must be between 1 and " + ItemSpec.MaxStackLimit);
            }

            return maxStack;
        }
    }
}

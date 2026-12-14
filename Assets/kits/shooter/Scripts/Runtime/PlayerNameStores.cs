using System;
using GameKit.Core;
using GameKit.Runtime;
using Shooter.Core;

namespace Shooter.Runtime
{
    // core の PlayerNameStore に、サーバーが受け取るときと同じ名前の決まり (PlayerDisplayName) を渡して作る
    public static class PlayerNameStores
    {
        // 長さを渡せるのは、試合の設定 (NetMatchSettings.MaxDisplayNameLength) を変えたゲームがその上限で保存するため
        public static PlayerNameStore Create(
            string key = PlayerNameStore.DefaultKey, int maxLength = NetMatchSettings.DefaultMaxDisplayNameLength)
        {
            if (maxLength < 1 || maxLength > NetMatchSettings.MaxMaxDisplayNameLength)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(maxLength), maxLength, nameof(maxLength) + " must be between 1 and " + NetMatchSettings.MaxMaxDisplayNameLength);
            }

            return new PlayerNameStore(name => PlayerDisplayName.Sanitize(name, maxLength), maxLength, key);
        }
    }
}

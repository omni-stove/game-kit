using System;
using System.Collections.Generic;

namespace GameKit.Core
{
    // 版 FromVersion の中身を FromVersion + 1 の中身に書き換える 1 つの手順。upgrade は SaveMigration が写した中身を受け取り、その場で書き換える。
    // 値は SaveJson.Parse の返す形 (Dictionary<string, object>・List<object>・string・long・bool・null) で置き、直せない中身は FormatException で断る。
    // 版の項目は SaveMigration が書き換えるので、手順は触らなくてよい。
    public sealed class SaveMigrationStep
    {
        public SaveMigrationStep(int fromVersion, Action<Dictionary<string, object>> upgrade)
        {
            if (fromVersion < 0 || fromVersion == int.MaxValue)
            {
                throw new ArgumentOutOfRangeException(nameof(fromVersion), fromVersion, "the version must be from 0 to one below the int maximum");
            }

            FromVersion = fromVersion;
            Upgrade = upgrade ?? throw new ArgumentNullException(nameof(upgrade));
        }

        public int FromVersion { get; }

        public int ToVersion => FromVersion + 1;

        public Action<Dictionary<string, object>> Upgrade { get; }
    }
}

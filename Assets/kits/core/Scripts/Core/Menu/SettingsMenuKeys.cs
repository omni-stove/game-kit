using System;

namespace GameKit.Core
{
    // 保存先の既定のキーには "Shooter." で始まるもの (ControlSettingsStore・InputBindingOverridesStore) があり、
    // 既定のまま使うとキット同士で設定が混ざるので、キットの頭の文字列を必ず受け取ってキーを作る。
    public sealed class SettingsMenuKeys
    {
        public const string VolumeName = "VolumeSettings";

        public const string ControlsName = "ControlSettings";

        public const string BindingsName = "InputBindingOverrides";

        public const char Separator = '.';

        public const int MaxPrefixLength = 64;

        public SettingsMenuKeys(string prefix)
        {
            Prefix = Check(prefix);
            Volume = KeyOf(VolumeName);
            Controls = KeyOf(ControlsName);
            Bindings = KeyOf(BindingsName);
        }

        public string Prefix { get; }

        public string Volume { get; }

        public string Controls { get; }

        public string Bindings { get; }

        public static bool IsValidPrefix(string prefix)
        {
            if (string.IsNullOrEmpty(prefix) || prefix.Length > MaxPrefixLength || prefix[0] == Separator || prefix[prefix.Length - 1] == Separator)
            {
                return false;
            }

            foreach (var c in prefix)
            {
                if (char.IsControl(c) || char.IsWhiteSpace(c))
                {
                    return false;
                }
            }

            return true;
        }

        public string KeyOf(string name)
        {
            if (string.IsNullOrEmpty(name))
            {
                throw new ArgumentException("name must not be empty", nameof(name));
            }

            return Prefix + Separator + name;
        }

        public override string ToString()
        {
            return Prefix;
        }

        private static string Check(string prefix)
        {
            if (prefix == null)
            {
                throw new ArgumentNullException(nameof(prefix), "pass the kit's key prefix (such as Platformer) so its settings do not mix with another kit's");
            }

            if (!IsValidPrefix(prefix))
            {
                throw new ArgumentException(
                    "the key prefix must be 1 to " + MaxPrefixLength + " characters without spaces, control characters, or a leading or trailing '"
                    + Separator + "': '" + prefix + "'",
                    nameof(prefix));
            }

            return prefix;
        }
    }
}

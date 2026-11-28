using System;
using System.Collections.Generic;
using System.Text;

namespace GameKit.Core.Tests
{
    // ControlSettings の "game" を確かめるための、値を 1 つだけ持つゲームの設定。
    internal sealed class TestGameControlSettings : IGameControlSettings, IEquatable<TestGameControlSettings>
    {
        public TestGameControlSettings(int level)
        {
            Level = level;
        }

        public int Level { get; }

        public void WriteJson(StringBuilder builder)
        {
            builder.Append('{');
            ControlSettingsJson.AppendAmount(builder, "level", Level);
            builder.Append('}');
        }

        public bool Equals(TestGameControlSettings other)
        {
            return other != null && other.Level == Level;
        }

        public override bool Equals(object obj)
        {
            return Equals(obj as TestGameControlSettings);
        }

        public override int GetHashCode()
        {
            return Level;
        }
    }

    // 版 3 から版 14 までは根に "legacyLevel" を書いていた、という体のゲームの形式。
    internal sealed class TestGameControlSettingsFormat : IGameControlSettingsFormat
    {
        public const int DefaultLevel = 5;

        private static readonly ControlValueRange _range = new ControlValueRange(0, 10, DefaultLevel);

        public static TestGameControlSettingsFormat Instance { get; } = new TestGameControlSettingsFormat();

        public IGameControlSettings Defaults { get; } = new TestGameControlSettings(DefaultLevel);

        public int LastVersion { get; private set; }

        public string LastPath { get; private set; }

        public IGameControlSettings Read(IReadOnlyDictionary<string, object> fields, int version, string path, ICollection<string> problems)
        {
            LastVersion = version;
            LastPath = path;
            if (version >= ControlSettings.GameSectionVersion)
            {
                ControlSettingsJson.ReportUnknownKeys(fields, key => key == "level", path, problems);
                return new TestGameControlSettings(ControlSettingsJson.ReadAmount(fields, "level", path, _range, DefaultLevel, problems));
            }

            return version >= 3
                ? new TestGameControlSettings(ControlSettingsJson.ReadAmount(fields, "legacyLevel", path, _range, DefaultLevel, problems))
                : Defaults;
        }

        public bool IsLegacyRootKey(string key, int version)
        {
            return key == "legacyLevel" && version >= 3 && version < ControlSettings.GameSectionVersion;
        }
    }
}

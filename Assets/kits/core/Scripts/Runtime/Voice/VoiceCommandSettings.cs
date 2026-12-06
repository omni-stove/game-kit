using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Text;
using GameKit.Core;

namespace GameKit.Runtime
{
    // 声で命令する入力の設定。ボイスチャットの VoiceSettings とは別に保存する。
    public sealed class VoiceCommandSettings : IEquatable<VoiceCommandSettings>
    {
        public const int CurrentVersion = 1;

        public const VoiceCaptureMode DefaultMode = VoiceCaptureMode.PushToTalk;

        private const string _versionKey = "version";
        private const string _microphoneKey = "microphone";
        private const string _modeKey = "mode";
        private const string _languageKey = "language";

        private static readonly string[] _keys = { _versionKey, _microphoneKey, _modeKey, _languageKey };

        public static readonly VoiceCommandSettings Default = new VoiceCommandSettings(string.Empty, DefaultMode, string.Empty);

        public VoiceCommandSettings(string microphone, VoiceCaptureMode mode, string languageCode)
        {
            if (mode != VoiceCaptureMode.PushToTalk && mode != VoiceCaptureMode.VoiceActivity)
            {
                throw new ArgumentOutOfRangeException(nameof(mode), mode, nameof(mode) + " is not a defined " + nameof(VoiceCaptureMode));
            }

            var code = languageCode?.Trim() ?? string.Empty;
            if (code.Length > 0 && !GameLanguage.IsValidCode(code))
            {
                throw new ArgumentException("'" + code + "' is not a language code", nameof(languageCode));
            }

            Microphone = microphone ?? string.Empty;
            Mode = mode;
            LanguageCode = code;
        }

        // マイクの名前。空なら端末の既定のマイク。
        public string Microphone { get; }

        public VoiceCaptureMode Mode { get; }

        public bool PushToTalk => Mode == VoiceCaptureMode.PushToTalk;

        // 認識に使う言語のコード。空ならゲームの言語に合わせる。
        public string LanguageCode { get; }

        public bool FollowsGameLanguage => LanguageCode.Length == 0;

        public GameLanguage LanguageOr(GameLanguage gameLanguage)
        {
            return FollowsGameLanguage ? gameLanguage : new GameLanguage(LanguageCode);
        }

        public VoiceCommandSettings WithMicrophone(string microphone)
        {
            return new VoiceCommandSettings(microphone, Mode, LanguageCode);
        }

        public VoiceCommandSettings WithMode(VoiceCaptureMode mode)
        {
            return new VoiceCommandSettings(Microphone, mode, LanguageCode);
        }

        public VoiceCommandSettings WithLanguageCode(string languageCode)
        {
            return new VoiceCommandSettings(Microphone, Mode, languageCode);
        }

        public string ToJson()
        {
            var builder = new StringBuilder();
            builder.Append('{');
            SaveJson.AppendString(builder, _versionKey);
            builder.Append(':').Append(CurrentVersion.ToString(CultureInfo.InvariantCulture)).Append(',');
            SaveJson.AppendString(builder, _microphoneKey);
            builder.Append(':');
            SaveJson.AppendString(builder, Microphone);
            builder.Append(',');
            SaveJson.AppendString(builder, _modeKey);
            builder.Append(':');
            SaveJson.AppendString(builder, Mode.ToString());
            builder.Append(',');
            SaveJson.AppendString(builder, _languageKey);
            builder.Append(':');
            SaveJson.AppendString(builder, LanguageCode);
            builder.Append('}');
            return builder.ToString();
        }

        public static VoiceCommandSettings FromJson(string json, out IReadOnlyList<string> problems)
        {
            if (json == null)
            {
                throw new ArgumentNullException(nameof(json));
            }

            var found = new List<string>();
            problems = new ReadOnlyCollection<string>(found);
            object parsed;
            try
            {
                parsed = SaveJson.Parse(json);
            }
            catch (FormatException e)
            {
                found.Add("not valid JSON: " + e.Message);
                return Default;
            }

            if (!(parsed is Dictionary<string, object> root))
            {
                found.Add("the root must be an object");
                return Default;
            }

            // 形式が変わったときに古い解釈で読み違えないよう、読めるバージョンでなければ中身は見ない
            if (!root.TryGetValue(_versionKey, out var versionValue) || !(versionValue is long version)
                || version < 1 || version > CurrentVersion)
            {
                found.Add("unsupported version (expected 1 to " + CurrentVersion.ToString(CultureInfo.InvariantCulture) + ")");
                return Default;
            }

            foreach (var key in root.Keys)
            {
                if (Array.IndexOf(_keys, key) < 0)
                {
                    found.Add("ignored unknown key '" + key + "'");
                }
            }

            var microphone = Default.Microphone;
            if (root.TryGetValue(_microphoneKey, out var microphoneValue))
            {
                if (microphoneValue is string name)
                {
                    microphone = name;
                }
                else
                {
                    found.Add("'" + _microphoneKey + "' must be a string");
                }
            }

            var mode = Default.Mode;
            if (root.TryGetValue(_modeKey, out var modeValue))
            {
                if (modeValue is string modeName && TryParseMode(modeName, out var parsedMode))
                {
                    mode = parsedMode;
                }
                else
                {
                    found.Add("'" + _modeKey + "' must be " + nameof(VoiceCaptureMode.PushToTalk) + " or " + nameof(VoiceCaptureMode.VoiceActivity));
                }
            }

            var language = Default.LanguageCode;
            if (root.TryGetValue(_languageKey, out var languageValue))
            {
                if (languageValue is string code && (code.Trim().Length == 0 || GameLanguage.IsValidCode(code.Trim())))
                {
                    language = code;
                }
                else
                {
                    found.Add("'" + _languageKey + "' must be empty or a language code");
                }
            }

            return new VoiceCommandSettings(microphone, mode, language);
        }

        public bool Equals(VoiceCommandSettings other)
        {
            return other != null
                && string.Equals(Microphone, other.Microphone, StringComparison.Ordinal)
                && Mode == other.Mode
                && string.Equals(LanguageCode, other.LanguageCode, StringComparison.Ordinal);
        }

        public override bool Equals(object obj)
        {
            return obj is VoiceCommandSettings other && Equals(other);
        }

        public override int GetHashCode()
        {
            return HashCode.Combine(Microphone, Mode, LanguageCode);
        }

        public override string ToString()
        {
            return "microphone=" + (Microphone.Length == 0 ? "(default)" : Microphone) + " mode=" + Mode
                + " language=" + (FollowsGameLanguage ? "(game)" : LanguageCode);
        }

        // Enum.TryParse は数字の文字列も通すので、名前だけを受ける。
        private static bool TryParseMode(string name, out VoiceCaptureMode mode)
        {
            switch (name)
            {
                case nameof(VoiceCaptureMode.PushToTalk):
                    mode = VoiceCaptureMode.PushToTalk;
                    return true;
                case nameof(VoiceCaptureMode.VoiceActivity):
                    mode = VoiceCaptureMode.VoiceActivity;
                    return true;
                default:
                    mode = DefaultMode;
                    return false;
            }
        }
    }
}

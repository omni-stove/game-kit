using System;

namespace GameKit.Core
{
    public sealed class ConsentDocument
    {
        public const bool DefaultRequired = true;

        // 引数名は consent.json の項目名と同じにする。SpecJsonReader が ArgumentException の ParamName で断った項目を示すため。
        // 文の中身を持たずキーだけ持つのは、言語ごとの文を文字列表から引き、文の差し替えで Spec を書き換えずに済ませるため。
        public ConsentDocument(string id, int version, string titleKey, string bodyKey, bool required = DefaultRequired)
        {
            if (string.IsNullOrWhiteSpace(id))
            {
                throw new ArgumentException("a consent document needs an id", nameof(id));
            }

            if (version < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(version), version, "version must be at least 1");
            }

            if (string.IsNullOrWhiteSpace(titleKey))
            {
                throw new ArgumentException($"consent document '{id}' needs a text key for its title", nameof(titleKey));
            }

            if (string.IsNullOrWhiteSpace(bodyKey))
            {
                throw new ArgumentException($"consent document '{id}' needs a text key for its body", nameof(bodyKey));
            }

            Id = id.Trim();
            Version = version;
            TitleKey = SpecGuard.NameKey(titleKey);
            BodyKey = SpecGuard.NameKey(bodyKey);
            Required = required;
        }

        public string Id { get; }

        public int Version { get; }

        public string TitleKey { get; }

        public string BodyKey { get; }

        // 必須の文書 (EULA など) は断るとゲームを始められない。必須でない文書 (テレメトリなど) は断っても遊べ、その機能だけ止まる。
        public bool Required { get; }
    }
}

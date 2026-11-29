using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace GameKit.Core
{
    // プレイヤーが文書ごとにどの版へどう答えたか。書き換えるたびに新しい記録を返すのは、保存に失敗したときに手元の答えだけ先に変わらないようにするため。
    public sealed class ConsentRecord
    {
        public const int CurrentFormat = 1;

        public const string FormatKey = "format";
        public const string AnswersKey = "answers";
        public const string IdKey = "id";
        public const string VersionKey = "version";
        public const string GrantedKey = "granted";
        public const string AnsweredAtKey = "answeredAt";

        private readonly SortedDictionary<string, ConsentAnswer> _answers;

        private ConsentRecord(SortedDictionary<string, ConsentAnswer> answers)
        {
            _answers = answers;
            Answers = new List<ConsentAnswer>(answers.Values).AsReadOnly();
        }

        public static ConsentRecord Empty { get; } = new ConsentRecord(new SortedDictionary<string, ConsentAnswer>(StringComparer.Ordinal));

        // 序数順に並べるのは、保存する JSON が答えた順で揺れないようにするため。
        public IReadOnlyList<ConsentAnswer> Answers { get; }

        public ConsentAnswer Find(string documentId)
        {
            if (documentId == null)
            {
                return null;
            }

            return _answers.TryGetValue(documentId, out var answer) ? answer : null;
        }

        public ConsentRecord With(ConsentAnswer answer)
        {
            if (answer == null)
            {
                throw new ArgumentNullException(nameof(answer));
            }

            var answers = new SortedDictionary<string, ConsentAnswer>(_answers, StringComparer.Ordinal);
            answers[answer.DocumentId] = answer;
            return new ConsentRecord(answers);
        }

        public ConsentRecord Without(string documentId)
        {
            if (Find(documentId) == null)
            {
                return this;
            }

            var answers = new SortedDictionary<string, ConsentAnswer>(_answers, StringComparer.Ordinal);
            answers.Remove(documentId);
            return new ConsentRecord(answers);
        }

        // 記録の版が Spec より新しいとき (新しい版のゲームで答えた後に古い版で起動したとき) は今の版に答えたものと読む。同じ文書へ何度も答えさせないため。
        public ConsentStatus StatusOf(ConsentDocument document)
        {
            if (document == null)
            {
                throw new ArgumentNullException(nameof(document));
            }

            var answer = Find(document.Id);
            if (answer == null)
            {
                return ConsentStatus.Unanswered;
            }

            if (answer.Version < document.Version)
            {
                return ConsentStatus.Outdated;
            }

            return answer.Granted ? ConsentStatus.Granted : ConsentStatus.Declined;
        }

        public bool IsGranted(ConsentDocument document)
        {
            return StatusOf(document) == ConsentStatus.Granted;
        }

        // 必須でない文書を断った答えは、版が上がるまで尋ね直さない。断ったのに起動のたびに尋ねると同意を迫ることになるため。
        public bool NeedsAnswer(ConsentDocument document)
        {
            switch (StatusOf(document))
            {
                case ConsentStatus.Unanswered:
                case ConsentStatus.Outdated:
                    return true;
                case ConsentStatus.Declined:
                    return document.Required;
                default:
                    return false;
            }
        }

        public IReadOnlyList<ConsentDocument> Pending(ConsentSpec spec)
        {
            if (spec == null)
            {
                throw new ArgumentNullException(nameof(spec));
            }

            var pending = new List<ConsentDocument>();
            foreach (var document in spec.Documents)
            {
                if (NeedsAnswer(document))
                {
                    pending.Add(document);
                }
            }

            return pending.AsReadOnly();
        }

        public bool AllRequiredGranted(ConsentSpec spec)
        {
            if (spec == null)
            {
                throw new ArgumentNullException(nameof(spec));
            }

            foreach (var document in spec.Documents)
            {
                if (document.Required && !IsGranted(document))
                {
                    return false;
                }
            }

            return true;
        }

        public string ToJson()
        {
            var builder = new StringBuilder("{");
            SaveJson.AppendString(builder, FormatKey);
            builder.Append(':').Append(CurrentFormat.ToString(CultureInfo.InvariantCulture)).Append(',');
            SaveJson.AppendString(builder, AnswersKey);
            builder.Append(":[");
            var first = true;
            foreach (var answer in Answers)
            {
                if (!first)
                {
                    builder.Append(',');
                }

                first = false;
                builder.Append('{');
                SaveJson.AppendString(builder, IdKey);
                builder.Append(':');
                SaveJson.AppendString(builder, answer.DocumentId);
                builder.Append(',');
                SaveJson.AppendString(builder, VersionKey);
                builder.Append(':').Append(answer.Version.ToString(CultureInfo.InvariantCulture)).Append(',');
                SaveJson.AppendString(builder, GrantedKey);
                builder.Append(':').Append(answer.Granted ? "true" : "false").Append(',');
                SaveJson.AppendString(builder, AnsweredAtKey);
                builder.Append(':').Append(answer.AnsweredAtUnixSeconds.ToString(CultureInfo.InvariantCulture));
                builder.Append('}');
            }

            return builder.Append("]}").ToString();
        }

        // 読めない保存は FormatException にし、呼ぶ側が答え無しから尋ね直すか決める。
        public static ConsentRecord FromJson(string text)
        {
            if (text == null)
            {
                throw new ArgumentNullException(nameof(text));
            }

            if (!(SaveJson.Parse(text) is Dictionary<string, object> map))
            {
                throw Error("the top level must be an object");
            }

            var format = ReadLong(map, FormatKey, string.Empty);
            if (format != CurrentFormat)
            {
                throw Error("format " + format.ToString(CultureInfo.InvariantCulture) + " is not " + CurrentFormat.ToString(CultureInfo.InvariantCulture));
            }

            if (!map.TryGetValue(AnswersKey, out var listValue) || !(listValue is List<object> list))
            {
                throw Error("'" + AnswersKey + "' must be an array");
            }

            var answers = new SortedDictionary<string, ConsentAnswer>(StringComparer.Ordinal);
            for (var i = 0; i < list.Count; i++)
            {
                var where = AnswersKey + "[" + i.ToString(CultureInfo.InvariantCulture) + "]";
                if (!(list[i] is Dictionary<string, object> entry))
                {
                    throw Error("'" + where + "' must be an object");
                }

                if (!entry.TryGetValue(IdKey, out var idValue) || !(idValue is string id))
                {
                    throw Error("'" + where + "." + IdKey + "' must be a string");
                }

                var version = ReadLong(entry, VersionKey, where + ".");
                if (version < 1 || version > int.MaxValue)
                {
                    throw Error("'" + where + "." + VersionKey + "' is out of range");
                }

                if (!entry.TryGetValue(GrantedKey, out var grantedValue) || !(grantedValue is bool granted))
                {
                    throw Error("'" + where + "." + GrantedKey + "' must be true or false");
                }

                var answeredAt = ReadLong(entry, AnsweredAtKey, where + ".");

                ConsentAnswer answer;
                try
                {
                    answer = new ConsentAnswer(id, (int)version, granted, answeredAt);
                }
                catch (ArgumentException e)
                {
                    throw Error("'" + where + "': " + e.Message, e);
                }

                if (answers.ContainsKey(answer.DocumentId))
                {
                    throw Error("document '" + answer.DocumentId + "' is answered more than once");
                }

                answers.Add(answer.DocumentId, answer);
            }

            return new ConsentRecord(answers);
        }

        private static long ReadLong(Dictionary<string, object> map, string key, string prefix)
        {
            if (!map.TryGetValue(key, out var value) || value == null)
            {
                throw Error("'" + prefix + key + "' is missing");
            }

            if (!(value is long number))
            {
                throw Error("'" + prefix + key + "' must be an integer");
            }

            return number;
        }

        private static FormatException Error(string message, Exception inner = null)
        {
            return new FormatException("invalid consent record: " + message, inner);
        }
    }
}

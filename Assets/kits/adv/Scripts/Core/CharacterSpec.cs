using System;
using System.Collections.Generic;
using GameKit.Core;

namespace Adv.Core
{
    // 引数名を JSON の項目名と同じにするのは、SpecJsonReader が断った引数名からどの項目の誤りかを示すため。
    public sealed class CharacterSpec
    {
        public CharacterSpec(string id, string nameKey, IReadOnlyList<string> expressionIds = null)
        {
            Id = SpecLists.Id(id, nameof(id));
            NameKey = SpecLists.Id(nameKey, nameof(nameKey));
            if (expressionIds == null)
            {
                ExpressionIds = Array.Empty<string>();
                return;
            }

            var copy = new string[expressionIds.Count];
            var seen = new HashSet<string>(StringComparer.Ordinal);
            for (var i = 0; i < copy.Length; i++)
            {
                var expression = SpecLists.Id(expressionIds[i], nameof(expressionIds));
                if (!seen.Add(expression))
                {
                    throw new ArgumentException("character '" + Id + "' has the expression '" + expression + "' twice", nameof(expressionIds));
                }

                copy[i] = expression;
            }

            ExpressionIds = Array.AsReadOnly(copy);
        }

        public string Id { get; }

        public string NameKey { get; }

        // 空なら立ち絵を持たない (声や地の文だけの人物)。
        public IReadOnlyList<string> ExpressionIds { get; }

        public bool HasExpression(string expressionId)
        {
            if (expressionId == null)
            {
                return false;
            }

            foreach (var id in ExpressionIds)
            {
                if (string.Equals(id, expressionId, StringComparison.Ordinal))
                {
                    return true;
                }
            }

            return false;
        }
    }
}

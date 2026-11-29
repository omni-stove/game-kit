using System;
using System.Collections.Generic;
using System.Globalization;

namespace GameKit.Core
{
    // CLDR の複数形の条件 (例: "v = 0 and i % 10 = 2..4 and i % 100 != 12..14") を読んで数に当てる。
    // 言語ごとの規則をコードに持たず data から読むので、CLDR の表の文字列をそのまま書けるようにしている。
    // '@integer' や '@decimal' から後ろは CLDR の例の数なので読み飛ばす。
    public sealed class PluralRule
    {
        public static PluralRule Always { get; } = new PluralRule(string.Empty, Array.Empty<Relation[]>());

        private readonly Relation[][] _alternatives;

        private PluralRule(string source, Relation[][] alternatives)
        {
            Source = source;
            _alternatives = alternatives;
        }

        public string Source { get; }

        public static PluralRule Parse(string condition)
        {
            if (!TryParse(condition, out var rule, out var error))
            {
                throw new FormatException(error);
            }

            return rule;
        }

        public static bool TryParse(string condition, out PluralRule rule, out string error)
        {
            if (condition == null)
            {
                throw new ArgumentNullException(nameof(condition));
            }

            rule = null;
            var sample = condition.IndexOf('@');
            var body = (sample < 0 ? condition : condition.Substring(0, sample)).Trim();
            if (body.Length == 0)
            {
                rule = Always;
                error = null;
                return true;
            }

            if (!Tokenize(body, out var tokens, out error))
            {
                return false;
            }

            var reader = new Reader(tokens);
            var alternatives = new List<Relation[]>();
            while (true)
            {
                var all = new List<Relation>();
                while (true)
                {
                    if (!TryReadRelation(reader, out var relation, out error))
                    {
                        return false;
                    }

                    all.Add(relation);
                    if (!reader.TakeWord("and"))
                    {
                        break;
                    }
                }

                alternatives.Add(all.ToArray());
                if (!reader.TakeWord("or"))
                {
                    break;
                }
            }

            if (!reader.AtEnd)
            {
                error = $"unexpected '{reader.Peek.Text}' in '{body}'";
                return false;
            }

            rule = new PluralRule(body, alternatives.ToArray());
            error = null;
            return true;
        }

        // 条件の無い規則はどの数にも合う。other の規則がこれになる。
        public bool Matches(PluralOperands operands)
        {
            if (_alternatives.Length == 0)
            {
                return true;
            }

            if (!operands.IsFinite)
            {
                return false;
            }

            foreach (var all in _alternatives)
            {
                var ok = true;
                foreach (var relation in all)
                {
                    if (!relation.Matches(operands))
                    {
                        ok = false;
                        break;
                    }
                }

                if (ok)
                {
                    return true;
                }
            }

            return false;
        }

        public override string ToString()
        {
            return Source;
        }

        private static bool TryReadRelation(Reader reader, out Relation relation, out string error)
        {
            relation = default;
            var operandToken = reader.Next();
            if (operandToken.Kind != TokenKind.Word || operandToken.Text.Length != 1 || "nivwftec".IndexOf(operandToken.Text[0]) < 0)
            {
                error = $"expected an operand (n, i, v, w, f, t, e or c) but found '{operandToken.Text}'";
                return false;
            }

            long modulus = 0;
            if (reader.TakeSymbol("%"))
            {
                var modToken = reader.Next();
                if (modToken.Kind != TokenKind.Number || modToken.Value == 0)
                {
                    error = $"expected a positive number after '%' but found '{modToken.Text}'";
                    return false;
                }

                modulus = modToken.Value;
            }

            bool negate;
            if (reader.TakeSymbol("="))
            {
                negate = false;
            }
            else if (reader.TakeSymbol("!="))
            {
                negate = true;
            }
            else
            {
                error = $"expected '=' or '!=' but found '{reader.Peek.Text}'";
                return false;
            }

            var ranges = new List<(long Low, long High)>();
            while (true)
            {
                var low = reader.Next();
                if (low.Kind != TokenKind.Number)
                {
                    error = $"expected a number but found '{low.Text}'";
                    return false;
                }

                var high = low;
                if (reader.TakeSymbol(".."))
                {
                    high = reader.Next();
                    if (high.Kind != TokenKind.Number || high.Value < low.Value)
                    {
                        error = $"'{low.Text}..{high.Text}' is not a range";
                        return false;
                    }
                }

                ranges.Add((low.Value, high.Value));
                if (!reader.TakeSymbol(","))
                {
                    break;
                }
            }

            relation = new Relation(operandToken.Text[0], modulus, negate, ranges.ToArray());
            error = null;
            return true;
        }

        private static bool Tokenize(string text, out List<Token> tokens, out string error)
        {
            tokens = new List<Token>();
            var i = 0;
            while (i < text.Length)
            {
                var c = text[i];
                if (char.IsWhiteSpace(c))
                {
                    i++;
                    continue;
                }

                if (c >= '0' && c <= '9')
                {
                    var start = i;
                    while (i < text.Length && text[i] >= '0' && text[i] <= '9')
                    {
                        i++;
                    }

                    var digits = text.Substring(start, i - start);
                    if (!long.TryParse(digits, NumberStyles.None, CultureInfo.InvariantCulture, out var value))
                    {
                        error = $"'{digits}' is too large";
                        return false;
                    }

                    tokens.Add(new Token(TokenKind.Number, digits, value));
                    continue;
                }

                if (c >= 'a' && c <= 'z')
                {
                    var start = i;
                    while (i < text.Length && text[i] >= 'a' && text[i] <= 'z')
                    {
                        i++;
                    }

                    tokens.Add(new Token(TokenKind.Word, text.Substring(start, i - start), 0));
                    continue;
                }

                if (c == '!' && i + 1 < text.Length && text[i + 1] == '=')
                {
                    tokens.Add(new Token(TokenKind.Symbol, "!=", 0));
                    i += 2;
                    continue;
                }

                if (c == '.' && i + 1 < text.Length && text[i + 1] == '.')
                {
                    tokens.Add(new Token(TokenKind.Symbol, "..", 0));
                    i += 2;
                    continue;
                }

                if (c == '=' || c == '%' || c == ',')
                {
                    tokens.Add(new Token(TokenKind.Symbol, c.ToString(), 0));
                    i++;
                    continue;
                }

                error = $"unexpected character '{c}' in '{text}'";
                return false;
            }

            error = null;
            return true;
        }

        private enum TokenKind
        {
            End,
            Word,
            Number,
            Symbol,
        }

        private readonly struct Token
        {
            public Token(TokenKind kind, string text, long value)
            {
                Kind = kind;
                Text = text;
                Value = value;
            }

            public TokenKind Kind { get; }

            public string Text { get; }

            public long Value { get; }
        }

        private sealed class Reader
        {
            private static readonly Token _end = new Token(TokenKind.End, "(end)", 0);

            private readonly List<Token> _tokens;
            private int _at;

            public Reader(List<Token> tokens)
            {
                _tokens = tokens;
            }

            public bool AtEnd => _at >= _tokens.Count;

            public Token Peek => AtEnd ? _end : _tokens[_at];

            public Token Next()
            {
                var token = Peek;
                if (!AtEnd)
                {
                    _at++;
                }

                return token;
            }

            public bool TakeWord(string word)
            {
                return Take(TokenKind.Word, word);
            }

            public bool TakeSymbol(string symbol)
            {
                return Take(TokenKind.Symbol, symbol);
            }

            private bool Take(TokenKind kind, string text)
            {
                var token = Peek;
                if (token.Kind == kind && token.Text == text)
                {
                    _at++;
                    return true;
                }

                return false;
            }
        }

        private readonly struct Relation
        {
            private readonly char _operand;
            private readonly long _modulus;
            private readonly bool _negate;
            private readonly (long Low, long High)[] _ranges;

            public Relation(char operand, long modulus, bool negate, (long Low, long High)[] ranges)
            {
                _operand = operand;
                _modulus = modulus;
                _negate = negate;
                _ranges = ranges;
            }

            // n だけは小数を持つので double のまま剰余を取る。CLDR では 2.5 は n = 2..3 に合わない (範囲は整数の並び) ので、整数かも見る。
            public bool Matches(PluralOperands operands)
            {
                var value = ValueOf(operands);
                if (_modulus != 0)
                {
                    value %= _modulus;
                }

                var inRange = false;
                if (value == Math.Floor(value))
                {
                    foreach (var range in _ranges)
                    {
                        if (value >= range.Low && value <= range.High)
                        {
                            inRange = true;
                            break;
                        }
                    }
                }

                return inRange != _negate;
            }

            private double ValueOf(PluralOperands operands)
            {
                switch (_operand)
                {
                    case 'n':
                        return operands.N;
                    case 'i':
                        return operands.I;
                    case 'v':
                        return operands.V;
                    case 'w':
                        return operands.W;
                    case 'f':
                        return operands.F;
                    case 't':
                        return operands.T;
                    default:
                        return 0;
                }
            }
        }
    }
}

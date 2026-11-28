using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace GameKit.Core
{
    // JsonWriter は字下げして書くので使わない。セーブは前の版と同じく空白の無い 1 行で書く。
    public sealed class CampaignSaveWriter
    {
        private readonly StringBuilder _builder;
        private readonly Stack<Frame> _frames = new Stack<Frame>();
        private bool _needsComma;

        internal CampaignSaveWriter(StringBuilder builder)
        {
            _builder = builder ?? throw new ArgumentNullException(nameof(builder));
            _builder.Append('{');
            _frames.Push(new Frame(false));
        }

        public void String(string key, string value)
        {
            if (value == null)
            {
                throw new ArgumentNullException(nameof(value));
            }

            Key(key);
            SaveJson.AppendString(_builder, value);
            _needsComma = true;
        }

        public void Int(string key, int value)
        {
            Key(key);
            _builder.Append(value.ToString(CultureInfo.InvariantCulture));
            _needsComma = true;
        }

        public void BeginArray(string key)
        {
            Key(key);
            Open('[', true);
        }

        public void EndArray()
        {
            Close(']', true);
        }

        public void BeginObject()
        {
            Element();
            Open('{', false);
        }

        public void EndObject()
        {
            if (_frames.Count == 1)
            {
                throw new InvalidOperationException("the root object is closed by the save itself");
            }

            Close('}', false);
        }

        public void StringElement(string value)
        {
            if (value == null)
            {
                throw new ArgumentNullException(nameof(value));
            }

            Element();
            SaveJson.AppendString(_builder, value);
            _needsComma = true;
        }

        internal void Finish()
        {
            if (_frames.Count != 1)
            {
                throw new InvalidOperationException("an array or object was left open");
            }

            _frames.Pop();
            _builder.Append('}');
        }

        private void Key(string key)
        {
            if (string.IsNullOrEmpty(key))
            {
                throw new ArgumentException("key must not be empty", nameof(key));
            }

            var frame = Top();
            if (frame.IsArray)
            {
                throw new InvalidOperationException($"'{key}' is written inside an array; write an element instead");
            }

            if (!frame.Keys.Add(key))
            {
                throw new InvalidOperationException($"'{key}' is written twice in the same object");
            }

            Comma();
            SaveJson.AppendString(_builder, key);
            _builder.Append(':');
        }

        private void Element()
        {
            if (!Top().IsArray)
            {
                throw new InvalidOperationException("an element is written outside an array; write a key instead");
            }

            Comma();
        }

        private void Comma()
        {
            if (_needsComma)
            {
                _builder.Append(',');
            }
        }

        private void Open(char bracket, bool isArray)
        {
            _builder.Append(bracket);
            _frames.Push(new Frame(isArray));
            _needsComma = false;
        }

        private void Close(char bracket, bool isArray)
        {
            if (Top().IsArray != isArray)
            {
                throw new InvalidOperationException(isArray ? "no array is open" : "no object is open");
            }

            _frames.Pop();
            _builder.Append(bracket);
            _needsComma = true;
        }

        private Frame Top()
        {
            if (_frames.Count == 0)
            {
                throw new InvalidOperationException("the save has already been written");
            }

            return _frames.Peek();
        }

        private sealed class Frame
        {
            public Frame(bool isArray)
            {
                IsArray = isArray;
            }

            public bool IsArray { get; }

            public HashSet<string> Keys { get; } = new HashSet<string>(StringComparer.Ordinal);
        }
    }
}

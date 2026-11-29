using System;

namespace GameKit.Core
{
    public readonly struct ButtonGlyphResult : IEquatable<ButtonGlyphResult>
    {
        private ButtonGlyphResult(string key, InputDeviceKind device, bool fellBack)
        {
            Key = key;
            Device = device;
            FellBack = fellBack;
        }

        public static ButtonGlyphResult NotFound => default;

        public bool IsFound => Key != null;

        public string Key { get; }

        public InputDeviceKind Device { get; }

        public bool FellBack { get; }

        public static ButtonGlyphResult Found(string key, InputDeviceKind device, bool fellBack)
        {
            return new ButtonGlyphResult(SpecLists.Id(key, nameof(key)), device, fellBack);
        }

        public bool Equals(ButtonGlyphResult other)
        {
            return string.Equals(Key, other.Key, StringComparison.Ordinal) && Device == other.Device && FellBack == other.FellBack;
        }

        public override bool Equals(object obj)
        {
            return obj is ButtonGlyphResult other && Equals(other);
        }

        public static bool operator ==(ButtonGlyphResult left, ButtonGlyphResult right)
        {
            return left.Equals(right);
        }

        public static bool operator !=(ButtonGlyphResult left, ButtonGlyphResult right)
        {
            return !left.Equals(right);
        }

        public override int GetHashCode()
        {
            unchecked
            {
                var hash = Key == null ? 0 : StringComparer.Ordinal.GetHashCode(Key);
                hash = (hash * 397) ^ (int)Device;
                return (hash * 397) ^ (FellBack ? 1 : 0);
            }
        }

        public override string ToString()
        {
            return IsFound ? $"{Key} ({Device}{(FellBack ? ", fell back" : string.Empty)})" : "not found";
        }
    }
}

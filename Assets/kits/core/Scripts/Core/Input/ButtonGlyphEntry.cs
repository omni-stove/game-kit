using System;

namespace GameKit.Core
{
    public sealed class ButtonGlyphEntry
    {
        public ButtonGlyphEntry(string action, InputDeviceKind device, string key)
        {
            Action = SpecLists.Id(action, nameof(action));
            if (!Enum.IsDefined(typeof(InputDeviceKind), device))
            {
                throw new ArgumentException("device " + (int)device + " is not an input device kind", nameof(device));
            }

            Device = device;
            Key = SpecLists.Id(key, nameof(key));
        }

        public string Action { get; }

        public InputDeviceKind Device { get; }

        public string Key { get; }
    }
}

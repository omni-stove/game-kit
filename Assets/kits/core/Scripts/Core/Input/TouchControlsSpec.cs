using System;
using System.Collections.Generic;

namespace GameKit.Core
{
    public sealed class TouchControlsSpec
    {
        public const string DefaultStickId = "move";
        public const string DefaultButtonId = "jump";

        private readonly TouchStickSpec[] _sticks;
        private readonly TouchButtonSpec[] _buttons;

        public TouchControlsSpec(IReadOnlyList<TouchStickSpec> sticks, IReadOnlyList<TouchButtonSpec> buttons)
        {
            if (sticks == null)
            {
                throw new ArgumentNullException(nameof(sticks));
            }

            if (buttons == null)
            {
                throw new ArgumentNullException(nameof(buttons));
            }

            _sticks = SpecLists.UniqueById(sticks, stick => stick.Id, nameof(sticks));
            _buttons = SpecLists.UniqueById(buttons, button => button.Id, nameof(buttons));
        }

        // 左下に歩くスティック、右下に跳ぶボタン。アクション名は Unity の既定の Input Actions (InputSystem_Actions) の Player の名前。
        public static IReadOnlyList<TouchStickSpec> DefaultSticks { get; } = new[]
        {
            new TouchStickSpec(DefaultStickId, "Move", 0.18f, 0.28f),
        };

        public static IReadOnlyList<TouchButtonSpec> DefaultButtons { get; } = new[]
        {
            new TouchButtonSpec(DefaultButtonId, "Jump", 0.85f, 0.25f),
        };

        public static TouchControlsSpec Default { get; } = new TouchControlsSpec(DefaultSticks, DefaultButtons);

        public IReadOnlyList<TouchStickSpec> Sticks => _sticks;

        public IReadOnlyList<TouchButtonSpec> Buttons => _buttons;

        public TouchStickSpec FindStick(string id)
        {
            return SpecLists.FindById(_sticks, stick => stick.Id, id?.Trim());
        }

        public TouchButtonSpec FindButton(string id)
        {
            return SpecLists.FindById(_buttons, button => button.Id, id?.Trim());
        }
    }
}

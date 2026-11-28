using GameKit.Core;

namespace GameKit.Runtime
{
    public interface ISettingsSink
    {
        ControlSettings Current { get; }

        void Apply(ControlSettings settings);
    }
}

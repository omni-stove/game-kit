using GameKit.Core;

namespace GameKit.Runtime
{
    public interface IVolumeSettingsSink
    {
        VolumeSettings Current { get; }

        void Apply(VolumeSettings settings);
    }
}

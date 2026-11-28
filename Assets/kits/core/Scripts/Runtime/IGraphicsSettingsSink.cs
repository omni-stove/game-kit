using GameKit.Core;

namespace GameKit.Runtime
{
    public interface IGraphicsSettingsSink
    {
        GraphicsSettings Current { get; }

        void Apply(GraphicsSettings settings);
    }
}

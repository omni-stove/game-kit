using GameKit.Runtime;

namespace Shooter.Runtime
{
    public interface ICharacterHandSource
    {
        bool TryGetGrip(bool right, out HandGrip grip);
    }
}

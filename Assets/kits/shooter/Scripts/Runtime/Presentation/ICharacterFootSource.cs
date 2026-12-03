using UnityEngine;

namespace Shooter.Runtime
{
    public interface ICharacterFootSource
    {
        // rest は足の裏を置く世界の位置と向きで、前がつま先、上が甲。space は rest が付いて動く物で、無ければ null。
        bool TryGetFootRest(bool right, out Pose rest, out Transform space);
    }
}

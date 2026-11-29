using GameKit.Core;
using UnityEngine;

namespace Shooter.Runtime
{
    public sealed class OfflineParticipants : IParticipants
    {
        public bool TryGet(int id, out Participant participant)
        {
            var damageable = DamageableOf(CombatEvents.OfflineObject(id));
            if (damageable == null)
            {
                // オブジェクト名は名前にしない。差し替えたプレハブの名前 (EnemyRifleman(Clone) など) がそのまま出るため。
                participant = default;
                return false;
            }

            participant = new Participant(id, damageable.Id, null, damageable.IsLocalPlayer);
            return true;
        }

        // 敵の撃ち手 (EnemyAgent) と当たり (Damageable) の付く階層がずれていても、持った武器や置いた物が倒しても、同じ人として引けるよう、子・親・置いた人の順に探す。
        public static Damageable DamageableOf(GameObject gameObject)
        {
            if (gameObject == null)
            {
                return null;
            }

            var damageable = gameObject.GetComponent<Damageable>();
            if (damageable == null)
            {
                damageable = gameObject.GetComponentInChildren<Damageable>(true);
            }

            if (damageable == null)
            {
                damageable = gameObject.GetComponentInParent<Damageable>(true);
            }

            if (damageable == null)
            {
                var deployable = gameObject.GetComponentInParent<Deployable>(true);
                var owner = deployable != null ? deployable.Owner : null;
                if (owner != null && owner != gameObject)
                {
                    damageable = owner.GetComponentInParent<Damageable>(true);
                    if (damageable == null)
                    {
                        damageable = owner.GetComponentInChildren<Damageable>(true);
                    }
                }
            }

            return damageable;
        }
    }
}

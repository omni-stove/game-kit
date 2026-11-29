using System;
using GameKit.Core;

namespace Shooter.Core
{
    public static class DamageNumberHits
    {
        public static bool IsCritical(HitZone zone)
        {
            return zone == HitZone.Head || zone == HitZone.WeakPoint;
        }

        public static int Add(this DamageNumberFeed feed, HitConfirm confirm)
        {
            if (feed == null)
            {
                throw new ArgumentNullException(nameof(feed));
            }

            return feed.Add(confirm.Damage, IsCritical(confirm.Zone), confirm.Killed, confirm.Point);
        }
    }
}

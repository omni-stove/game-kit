using System;

namespace Arena.Core
{
    public static class RobotStatsComposer
    {
        public static RobotStats Compose(Loadout loadout, PartCatalog catalog)
        {
            return Compose(loadout, catalog, BodyStats.Default);
        }

        // 体力・重さ・ダウンしにくさはフレームの補正だけを、動きは脚の補正だけを baseline に足す。
        public static RobotStats Compose(Loadout loadout, PartCatalog catalog, BodyStats baseline)
        {
            if (baseline == null)
            {
                throw new ArgumentNullException(nameof(baseline));
            }

            var frame = Resolve(loadout, catalog, PartSlot.Frame);
            var legs = Resolve(loadout, catalog, PartSlot.Legs);
            var gun = Resolve(loadout, catalog, PartSlot.Gun);
            var bomb = Resolve(loadout, catalog, PartSlot.Bomb);
            var pod = Resolve(loadout, catalog, PartSlot.Pod);

            var f = frame.Modifiers;
            var l = legs.Modifiers;
            BodyStats body;
            try
            {
                body = new BodyStats(
                    Sum(baseline.MaxHealth, f.MaxHealth, "maxHealth"),
                    baseline.Weight + f.Weight,
                    baseline.DownResistance + f.DownResistance,
                    baseline.WalkSpeed + l.WalkSpeed,
                    Sum(baseline.JumpCount, l.JumpCount, "jumpCount"),
                    baseline.JumpPower + l.JumpPower,
                    baseline.AirDashSpeed + l.AirDashSpeed,
                    Sum(baseline.AirDashCount, l.AirDashCount, "airDashCount"),
                    baseline.LandingLagSeconds + l.LandingLagSeconds);
            }
            catch (ArgumentException e)
            {
                var part = IsFrameStat(e.ParamName) ? frame : legs;
                throw new LoadoutException(
                    part.Slot, part.Id, "part '" + part.Id + "' in the " + PartSlots.NameOf(part.Slot) + " slot makes " + e.ParamName + " out of range: " + e.Message, e);
            }

            return new RobotStats(body, gun.Shot, bomb.Shot, pod.Shot);
        }

        // 合成の前にスロットのパーツだけを引く。足りないスロット・知らない id・別のスロットのパーツを LoadoutException で断る。
        public static PartSpec Resolve(Loadout loadout, PartCatalog catalog, PartSlot slot)
        {
            if (loadout == null)
            {
                throw new ArgumentNullException(nameof(loadout));
            }

            if (catalog == null)
            {
                throw new ArgumentNullException(nameof(catalog));
            }

            var name = PartSlots.NameOf(slot);
            var id = loadout.IdOf(slot);
            if (id.Length == 0)
            {
                throw new LoadoutException(slot, id, "the " + name + " slot has no part");
            }

            if (!catalog.TryFind(id, out var part))
            {
                throw new LoadoutException(slot, id, "no part with id '" + id + "' for the " + name + " slot");
            }

            if (part.Slot != slot)
            {
                throw new LoadoutException(
                    slot, id, "part '" + id + "' is a " + PartSlots.NameOf(part.Slot) + " part and cannot go in the " + name + " slot");
            }

            return part;
        }

        private static bool IsFrameStat(string paramName)
        {
            return paramName == "maxHealth" || paramName == "weight" || paramName == "downResistance";
        }

        private static int Sum(int baseline, int modifier, string paramName)
        {
            var sum = (long)baseline + modifier;
            if (sum > int.MaxValue || sum < int.MinValue)
            {
                throw new ArgumentOutOfRangeException(paramName, sum, paramName + " is out of the 32-bit integer range");
            }

            return (int)sum;
        }
    }
}

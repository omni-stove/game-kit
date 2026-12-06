using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace Arena.Core
{
    public sealed class PartCatalog
    {
        public const string SturdyFrameId = "frame.sturdy";
        public const string NimbleFrameId = "frame.nimble";
        public const string SpringLegsId = "legs.spring";
        public const string GlideLegsId = "legs.glide";
        public const string NeedleGunId = "gun.needle";
        public const string LobBombId = "bomb.lob";
        public const string DrifterPodId = "pod.drifter";

        private readonly Dictionary<string, PartSpec> _byId = new Dictionary<string, PartSpec>(StringComparer.Ordinal);

        public static readonly PartCatalog Default = new PartCatalog(new[]
        {
            new PartSpec(
                PartSlot.Frame,
                SturdyFrameId,
                nameKey: "arena.part.frame.sturdy",
                visualId: "part.frame.sturdy",
                modifiers: new StatModifiers(maxHealth: 200, weight: 0.4f, downResistance: 0.5f)),
            new PartSpec(
                PartSlot.Frame,
                NimbleFrameId,
                nameKey: "arena.part.frame.nimble",
                visualId: "part.frame.nimble",
                modifiers: new StatModifiers(maxHealth: -100, weight: -0.25f, downResistance: -0.25f)),
            new PartSpec(
                PartSlot.Legs,
                SpringLegsId,
                nameKey: "arena.part.legs.spring",
                visualId: "part.legs.spring",
                modifiers: new StatModifiers(walkSpeed: -1f, jumpCount: 1, jumpPower: 2f, landingLagSeconds: 0.1f)),
            new PartSpec(
                PartSlot.Legs,
                GlideLegsId,
                nameKey: "arena.part.legs.glide",
                visualId: "part.legs.glide",
                modifiers: new StatModifiers(walkSpeed: 1f, jumpPower: -2f, airDashSpeed: 4f, airDashCount: 1)),
            new PartSpec(
                PartSlot.Gun,
                NeedleGunId,
                nameKey: "arena.part.gun.needle",
                visualId: "part.gun.needle",
                shot: new ShotPatternSpec(
                    ShotKind.Straight, count: 3, spread: 10f, speed: 40f, delay: 0.1f, lifetime: 1.5f, damage: 30, downPower: 15f, cooldown: 0.8f, radius: 0.2f)),
            new PartSpec(
                PartSlot.Bomb,
                LobBombId,
                nameKey: "arena.part.bomb.lob",
                visualId: "part.bomb.lob",
                shot: new ShotPatternSpec(
                    ShotKind.Arc, count: 1, speed: 14f, gravity: 20f, lifetime: 3f, damage: 60, downPower: 50f, cooldown: 1.6f, radius: 0.5f)),
            new PartSpec(
                PartSlot.Pod,
                DrifterPodId,
                nameKey: "arena.part.pod.drifter",
                visualId: "part.pod.drifter",
                shot: new ShotPatternSpec(
                    ShotKind.Pod, count: 2, spread: 40f, speed: 4f, turnRate: 90f, delay: 0.5f, lifetime: 6f, damage: 40, downPower: 30f, cooldown: 3f, radius: 0.4f,
                    burstRadius: 2.5f)),
        });

        public PartCatalog(IEnumerable<PartSpec> parts)
        {
            if (parts == null)
            {
                throw new ArgumentNullException(nameof(parts));
            }

            var list = new List<PartSpec>();
            foreach (var part in parts)
            {
                if (part == null)
                {
                    throw new ArgumentException("parts must not contain null", nameof(parts));
                }

                if (!_byId.TryAdd(part.Id, part))
                {
                    throw new ArgumentException("part id '" + part.Id + "' is used by more than one part", nameof(parts));
                }

                list.Add(part);
            }

            Parts = new ReadOnlyCollection<PartSpec>(list);
        }

        public IReadOnlyList<PartSpec> Parts { get; }

        public bool Contains(string id)
        {
            return id != null && _byId.ContainsKey(id);
        }

        public bool TryFind(string id, out PartSpec part)
        {
            part = null;
            return id != null && _byId.TryGetValue(id, out part);
        }

        public PartSpec Find(string id)
        {
            if (id == null)
            {
                throw new ArgumentNullException(nameof(id));
            }

            if (!_byId.TryGetValue(id, out var part))
            {
                throw new ArgumentOutOfRangeException(nameof(id), id, "no part with this id");
            }

            return part;
        }

        public IReadOnlyList<PartSpec> InSlot(PartSlot slot)
        {
            var found = new List<PartSpec>();
            foreach (var part in Parts)
            {
                if (part.Slot == slot)
                {
                    found.Add(part);
                }
            }

            return found;
        }
    }
}

using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using GameKit.Core;

namespace Shooter.Core
{
    public sealed class CampaignLoadout : ICampaignSavePart
    {
        public const int WithoutAttachmentsVersion = 2;

        private const string _equippedWeaponIdKey = "equippedWeaponId";
        private const string _weaponsKey = "weapons";
        private const string _weaponIdKey = "id";
        private const string _ammoInMagazineKey = "ammoInMagazine";
        private const string _reserveAmmoKey = "reserveAmmo";
        private const string _attachmentsKey = "attachments";

        private static readonly string[] _weaponKeys = { _weaponIdKey, _ammoInMagazineKey, _reserveAmmoKey, _attachmentsKey };

        private static readonly string[] _withoutAttachmentsWeaponKeys = { _weaponIdKey, _ammoInMagazineKey, _reserveAmmoKey };

        private static readonly IReadOnlyDictionary<string, IReadOnlyList<string>> _noAttachments =
            new ReadOnlyDictionary<string, IReadOnlyList<string>>(new Dictionary<string, IReadOnlyList<string>>());

        public CampaignLoadout(
            IEnumerable<WeaponAmmo> weapons,
            string equippedWeaponId,
            IReadOnlyDictionary<string, IReadOnlyList<string>> attachments = null)
        {
            if (weapons == null)
            {
                throw new ArgumentNullException(nameof(weapons));
            }

            var weaponList = new List<WeaponAmmo>();
            var weaponIds = new HashSet<string>(StringComparer.Ordinal);
            foreach (var weapon in weapons)
            {
                if (weapon == null)
                {
                    throw new ArgumentException("weapons must not contain null", nameof(weapons));
                }

                if (!weaponIds.Add(weapon.WeaponId))
                {
                    throw new ArgumentException($"duplicate weapon id '{weapon.WeaponId}'", nameof(weapons));
                }

                weaponList.Add(weapon);
            }

            equippedWeaponId ??= string.Empty;
            if (equippedWeaponId.Length > 0 && !weaponIds.Contains(equippedWeaponId))
            {
                throw new ArgumentException(
                    $"equipped weapon id '{equippedWeaponId}' is not one of the saved weapons", nameof(equippedWeaponId));
            }

            var attached = new Dictionary<string, IReadOnlyList<string>>(StringComparer.Ordinal);
            if (attachments != null)
            {
                foreach (var pair in attachments)
                {
                    if (!weaponIds.Contains(pair.Key ?? string.Empty))
                    {
                        throw new ArgumentException($"attachments are for weapon '{pair.Key}', which is not one of the saved weapons", nameof(attachments));
                    }

                    var itemIds = new List<string>();
                    foreach (var itemId in pair.Value ?? WeaponAttachments.None)
                    {
                        if (string.IsNullOrEmpty(itemId))
                        {
                            throw new ArgumentException($"attachments of weapon '{pair.Key}' must not contain an empty id", nameof(attachments));
                        }

                        itemIds.Add(itemId);
                    }

                    if (itemIds.Count > 0)
                    {
                        attached[pair.Key] = itemIds.AsReadOnly();
                    }
                }
            }

            Weapons = new ReadOnlyCollection<WeaponAmmo>(weaponList);
            EquippedWeaponId = equippedWeaponId;
            Attachments = attached.Count > 0 ? new ReadOnlyDictionary<string, IReadOnlyList<string>>(attached) : _noAttachments;
        }

        public static ICampaignSavePartFormat<CampaignLoadout> Format { get; } = new LoadoutFormat();

        public IReadOnlyList<WeaponAmmo> Weapons { get; }

        public string EquippedWeaponId { get; }

        public IReadOnlyDictionary<string, IReadOnlyList<string>> Attachments { get; }

        public WeaponAmmo FindWeapon(string weaponId)
        {
            foreach (var weapon in Weapons)
            {
                if (string.Equals(weapon.WeaponId, weaponId, StringComparison.Ordinal))
                {
                    return weapon;
                }
            }

            return null;
        }

        public void Write(CampaignSaveWriter writer)
        {
            if (writer == null)
            {
                throw new ArgumentNullException(nameof(writer));
            }

            writer.String(_equippedWeaponIdKey, EquippedWeaponId);
            writer.BeginArray(_weaponsKey);
            foreach (var weapon in Weapons)
            {
                writer.BeginObject();
                writer.String(_weaponIdKey, weapon.WeaponId);
                writer.Int(_ammoInMagazineKey, weapon.AmmoInMagazine);
                writer.Int(_reserveAmmoKey, weapon.ReserveAmmo);
                writer.BeginArray(_attachmentsKey);
                if (Attachments.TryGetValue(weapon.WeaponId, out var attached))
                {
                    foreach (var itemId in attached)
                    {
                        writer.StringElement(itemId);
                    }
                }

                writer.EndArray();
                writer.EndObject();
            }

            writer.EndArray();
        }

        private sealed class LoadoutFormat : ICampaignSavePartFormat<CampaignLoadout>
        {
            private static readonly string[] _keys = { _equippedWeaponIdKey, _weaponsKey };

            public IReadOnlyList<string> Keys => _keys;

            // 付け物の無い版のセーブも読めるよう、その版では付け物の項目を受け付けず、何も付けていないものとして読む。
            public CampaignLoadout Read(IReadOnlyDictionary<string, object> root, int version)
            {
                var withAttachments = version > WithoutAttachmentsVersion;
                var equippedWeaponId = CampaignSaveFields.ReadString(root, _equippedWeaponIdKey);
                var weapons = new List<WeaponAmmo>();
                var attachments = new Dictionary<string, IReadOnlyList<string>>(StringComparer.Ordinal);
                foreach (var entry in CampaignSaveFields.ReadObjects(root, _weaponsKey))
                {
                    CampaignSaveFields.RejectUnknownKeys(entry, withAttachments ? _weaponKeys : _withoutAttachmentsWeaponKeys);
                    var weaponId = CampaignSaveFields.ReadString(entry, _weaponIdKey);
                    weapons.Add(new WeaponAmmo(
                        weaponId,
                        CampaignSaveFields.ReadInt(entry, _ammoInMagazineKey),
                        CampaignSaveFields.ReadInt(entry, _reserveAmmoKey)));
                    if (!withAttachments)
                    {
                        continue;
                    }

                    var itemIds = CampaignSaveFields.ReadStrings(entry, _attachmentsKey);
                    if (itemIds.Count > 0)
                    {
                        attachments[weaponId] = itemIds;
                    }
                }

                return new CampaignLoadout(weapons, equippedWeaponId, attachments);
            }
        }
    }
}

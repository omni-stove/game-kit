using System;
using System.Collections.Generic;
using System.Linq;
using GameKit.Core;
using NUnit.Framework;

namespace Shooter.Core.Tests
{
    // Unity の EditMode テストと dotnet/Shooter.Campaign.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class CampaignLoadoutTests
    {
        private const string _rifleId = "6c1f3b2a-8d4e-4f7a-9b0c-2e5d7a1f4c83";
        private const string _handgunId = "b4e2a9d7-3c16-4a58-8f2e-7d0b9c6a1e45";

        // 付け物を持つ前の版 (2) が書いたセーブ。
        private const string _withoutAttachments =
            "{'version':2,'missionId':'m01','checkpointId':'cp2','health':75,'equippedWeaponId':'h'," +
            "'weapons':[{'id':'r','ammoInMagazine':12,'reserveAmmo':60},{'id':'h','ammoInMagazine':5,'reserveAmmo':24}]," +
            "'objectives':[{'id':'kills','state':'active','count':2},{'id':'exit','state':'locked','count':0}]}";

        // core へ移す前の CampaignSave (版 3) が書いたままの文字列。書き直しても 1 文字も変わらないことを確かめる。
        private const string _current =
            "{'version':3,'missionId':'m01','checkpointId':'cp2','health':75,'equippedWeaponId':'h'," +
            "'weapons':[{'id':'r','ammoInMagazine':12,'reserveAmmo':60,'attachments':['scope','grip']},{'id':'h','ammoInMagazine':5,'reserveAmmo':24,'attachments':[]}]," +
            "'objectives':[{'id':'kills','state':'active','count':2}]}";

        private static readonly string[] _sampleWeapons = { _rifleId + ":12/60", _handgunId + ":5/24" };
        private static readonly string[] _savedWeapons = { "r:12/60", "h:5/24" };
        private static readonly string[] _scopeAndGrip = { "scope", "grip" };
        private static readonly string[] _emptyId = { "" };
        private static readonly string[] _killsAndExit = { "kills:Active:2", "exit:Locked:0" };
        private static readonly string[] _weaponKeys = { "equippedWeaponId", "weapons" };

        [Test]
        public void ConstructorKeepsValues()
        {
            var loadout = Sample();

            Assert.That(loadout.EquippedWeaponId, Is.EqualTo(_handgunId));
            Assert.That(loadout.Weapons.Select(Describe), Is.EqualTo(_sampleWeapons));
            Assert.That(loadout.FindWeapon(_handgunId).AmmoInMagazine, Is.EqualTo(5));
            Assert.That(loadout.FindWeapon("missing"), Is.Null);
            Assert.That(loadout.Attachments, Is.Empty);
        }

        [Test]
        public void ReadsASaveWrittenBeforeAttachmentsWithNothingAttached()
        {
            var save = CampaignSave.FromJson(Json(_withoutAttachments), CampaignLoadout.Format);

            Assert.That(save.Version, Is.EqualTo(CampaignSave.CurrentVersion));
            Assert.That(save.MissionId, Is.EqualTo("m01"));
            Assert.That(save.CheckpointId, Is.EqualTo("cp2"));
            Assert.That(save.Health, Is.EqualTo(75));
            Assert.That(save.Part.EquippedWeaponId, Is.EqualTo("h"));
            Assert.That(save.Part.Weapons.Select(Describe), Is.EqualTo(_savedWeapons));
            Assert.That(save.Part.Attachments, Is.Empty);
            Assert.That(save.Objectives.Select(o => o.Id + ":" + o.State + ":" + o.Count), Is.EqualTo(_killsAndExit));
        }

        [Test]
        public void ASaveWrittenBeforeAttachmentsIsSavedAgainInTheCurrentFormat()
        {
            var resaved = CampaignSave.FromJson(Json(_withoutAttachments), CampaignLoadout.Format).ToJson();

            Assert.That(resaved, Is.EqualTo(Json(_withoutAttachments
                .Replace("'version':2", "'version':3", StringComparison.Ordinal)
                .Replace("'reserveAmmo':60}", "'reserveAmmo':60,'attachments':[]}", StringComparison.Ordinal)
                .Replace("'reserveAmmo':24}", "'reserveAmmo':24,'attachments':[]}", StringComparison.Ordinal))));
            Assert.That(CampaignSave.FromJson(resaved, CampaignLoadout.Format).Part.Weapons.Select(Describe), Is.EqualTo(_savedWeapons));
        }

        [Test]
        public void TheCurrentFormatIsWrittenBackUnchanged()
        {
            var save = CampaignSave.FromJson(Json(_current), CampaignLoadout.Format);

            Assert.That(save.ToJson(), Is.EqualTo(Json(_current)));
        }

        [Test]
        public void ReadsTheCurrentFormatsAttachments()
        {
            var save = CampaignSave.FromJson(Json(_current), CampaignLoadout.Format);

            Assert.That(save.Part.Attachments["r"], Is.EqualTo(_scopeAndGrip));
            Assert.That(save.Part.Attachments.ContainsKey("h"), Is.False);
            Assert.That(save.Part.Weapons, Has.Count.EqualTo(2));
        }

        [Test]
        public void RoundTripsThroughJson()
        {
            var save = Save(Sample(new Dictionary<string, IReadOnlyList<string>> { [_rifleId] = _scopeAndGrip }));

            var json = save.ToJson();
            var loaded = CampaignSave.FromJson(json, CampaignLoadout.Format);

            Assert.That(json, Does.Contain("\"reserveAmmo\":60,\"attachments\":[\"scope\",\"grip\"]}"));
            Assert.That(json, Does.Contain("\"reserveAmmo\":24,\"attachments\":[]}"));
            Assert.That(loaded.Part.EquippedWeaponId, Is.EqualTo(_handgunId));
            Assert.That(loaded.Part.Weapons.Select(Describe), Is.EqualTo(_sampleWeapons));
            Assert.That(loaded.Part.Attachments[_rifleId], Is.EqualTo(_scopeAndGrip));
            Assert.That(loaded.Part.Attachments.ContainsKey(_handgunId), Is.False);
        }

        [Test]
        public void RoundTripsWithoutWeaponsOrEquippedWeapon()
        {
            var save = Save(new CampaignLoadout(Array.Empty<WeaponAmmo>(), null));

            Assert.That(save.Part.EquippedWeaponId, Is.Empty);
            var loaded = CampaignSave.FromJson(save.ToJson(), CampaignLoadout.Format);
            Assert.That(loaded.Part.EquippedWeaponId, Is.Empty);
            Assert.That(loaded.Part.Weapons, Is.Empty);
        }

        [Test]
        public void DoesNotAcceptAmmoOutsideTheWeapons()
        {
            var json = Json(_withoutAttachments.Replace("'health':75,", "'health':75,'ammoInMagazine':1,", StringComparison.Ordinal));

            Assert.Throws<FormatException>(() => CampaignSave.FromJson(json, CampaignLoadout.Format));
        }

        [TestCase("'reserveAmmo':60,'attachments':['scope','grip']", "'reserveAmmo':60")]
        [TestCase("['scope','grip']", "['scope',2]")]
        [TestCase("['scope','grip']", "'scope'")]
        [TestCase("['scope','grip']", "['scope','']")]
        public void RejectsInvalidAttachments(string from, string to)
        {
            Assert.That(_current.Contains(from, StringComparison.Ordinal), Is.True);
            var json = Json(_current.Replace(from, to, StringComparison.Ordinal));

            Assert.Throws<FormatException>(() => CampaignSave.FromJson(json, CampaignLoadout.Format));
        }

        [Test]
        public void TheFormatWithoutAttachmentsDoesNotAcceptThem()
        {
            var json = Json(_withoutAttachments.Replace("'reserveAmmo':60}", "'reserveAmmo':60,'attachments':[]}", StringComparison.Ordinal));

            Assert.Throws<FormatException>(() => CampaignSave.FromJson(json, CampaignLoadout.Format));
        }

        // 項目が欠けている・余分・型違い・範囲外
        [TestCase("'equippedWeaponId':'h',", "")]
        [TestCase("'equippedWeaponId':'h'", "'equippedWeaponId':null")]
        [TestCase("'equippedWeaponId':'h'", "'equippedWeaponId':'knife'")]
        [TestCase("'weapons':[{'id':'r','ammoInMagazine':12,'reserveAmmo':60},{'id':'h','ammoInMagazine':5,'reserveAmmo':24}],", "")]
        [TestCase("'weapons':[", "'weapons':{},'w':[")]
        [TestCase("'weapons':[{'id':'r','ammoInMagazine':12,'reserveAmmo':60},{'id':'h','ammoInMagazine':5,'reserveAmmo':24}]", "'weapons':{}")]
        [TestCase("[{'id':'r'", "[1,{'id':'r'")]
        [TestCase("{'id':'h','ammoInMagazine':5", "{'id':'r','ammoInMagazine':5")]
        [TestCase("{'id':'r'", "{'id':''")]
        [TestCase("{'id':'r'", "{'id':3")]
        [TestCase("'ammoInMagazine':12", "'ammoInMagazine':-1")]
        [TestCase("'reserveAmmo':60", "'reserveAmmo':2147483648")]
        [TestCase("'reserveAmmo':60", "'reserveAmmo':60,'extra':1")]
        [TestCase("{'id':'h','ammoInMagazine':5,'reserveAmmo':24}", "{'id':'h','ammoInMagazine':5}")]
        public void RejectsInvalidWeaponFields(string from, string to)
        {
            Assert.That(_withoutAttachments.Contains(from, StringComparison.Ordinal), Is.True);
            var json = Json(_withoutAttachments.Replace(from, to, StringComparison.Ordinal));

            Assert.Throws<FormatException>(() => CampaignSave.FromJson(json, CampaignLoadout.Format));
        }

        [Test]
        public void ConstructorRejectsInvalidValues()
        {
            var rifle = new[] { new WeaponAmmo(_rifleId, 1, 1) };

            Assert.Throws<ArgumentNullException>(() => _ = new CampaignLoadout(null, ""));
            Assert.Throws<ArgumentException>(() => _ = new CampaignLoadout(new WeaponAmmo[] { null }, ""));
            Assert.Throws<ArgumentException>(() => _ = new CampaignLoadout(new[]
            {
                new WeaponAmmo(_rifleId, 1, 1),
                new WeaponAmmo(_rifleId, 2, 2),
            }, ""));
            Assert.Throws<ArgumentException>(() => _ = new CampaignLoadout(rifle, _handgunId), "equipped weapon is not saved");
            Assert.Throws<ArgumentException>(() => Sample(new Dictionary<string, IReadOnlyList<string>> { ["other"] = _scopeAndGrip }));
            Assert.Throws<ArgumentException>(() => Sample(new Dictionary<string, IReadOnlyList<string>> { [_rifleId] = _emptyId }));
        }

        [Test]
        public void EmptyAttachmentListsAreDropped()
        {
            var loadout = Sample(new Dictionary<string, IReadOnlyList<string>> { [_rifleId] = Array.Empty<string>(), [_handgunId] = null });

            Assert.That(loadout.Attachments, Is.Empty);
        }

        [Test]
        public void WritingNeedsAWriter()
        {
            Assert.Throws<ArgumentNullException>(() => Sample().Write(null));
        }

        [Test]
        public void TheFormatOwnsTheWeaponKeys()
        {
            Assert.That(CampaignLoadout.Format.Keys, Is.EquivalentTo(_weaponKeys));
            Assert.That(CampaignLoadout.WithoutAttachmentsVersion, Is.GreaterThanOrEqualTo(CampaignSave.OldestReadableVersion), "saves without attachments stay readable");
        }

        [Test]
        public void WeaponAmmoRejectsInvalidValues()
        {
            Assert.Throws<ArgumentNullException>(() => _ = new WeaponAmmo(null, 0, 0));
            Assert.Throws<ArgumentException>(() => _ = new WeaponAmmo("", 0, 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => _ = new WeaponAmmo(_rifleId, -1, 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => _ = new WeaponAmmo(_rifleId, 0, -1));
            Assert.Throws<ArgumentNullException>(() => WeaponAmmo.Of(null));
        }

        private static CampaignLoadout Sample(Dictionary<string, IReadOnlyList<string>> attachments = null)
        {
            return new CampaignLoadout(
                new[] { new WeaponAmmo(_rifleId, 12, 60), new WeaponAmmo(_handgunId, 5, 24) },
                _handgunId,
                attachments);
        }

        private static CampaignSave<CampaignLoadout> Save(CampaignLoadout loadout)
        {
            return new CampaignSave<CampaignLoadout>(
                "m01",
                "cp2",
                75,
                new[]
                {
                    new ObjectiveProgress("kills", ObjectiveState.Active, 2),
                    new ObjectiveProgress("exit", ObjectiveState.Locked, 0),
                },
                loadout);
        }

        private static string Describe(WeaponAmmo weapon)
        {
            return weapon.WeaponId + ":" + weapon.AmmoInMagazine + "/" + weapon.ReserveAmmo;
        }

        // 読みやすさのため ' で書いた JSON を " に直す。
        private static string Json(string text)
        {
            return text.Replace('\'', '"');
        }
    }
}

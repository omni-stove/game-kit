using System;
using System.IO;
using System.Linq;
using System.Reflection;
using GameKit.Cloth;
using Shooter.Editor;
using Shooter.Runtime;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Shooter.Tests.EditMode
{
    public sealed class KitReadmeTests
    {
        private static string ReadReadme()
        {
            return File.ReadAllText(AssetRoots.PhysicalPath(AssetRoots.BundledPath("README.md")));
        }

        [Test]
        public void TheReadmeNamesTheSubscriptionMembers()
        {
            var readme = ReadReadme();

            Assert.That(readme, Does.Contain("`" + nameof(GameKit.Runtime.GameSignal<object>.Value) + "`"));
            Assert.That(readme, Does.Contain("`" + nameof(GameKit.Runtime.GameSignal<object>.HasValue) + "`"));
            Assert.That(readme, Does.Contain("`" + nameof(GameKit.Runtime.GameSignal<object>.Changed) + "`"));
            Assert.That(readme, Does.Contain("`ModeStatus." + nameof(GameKit.Core.ModeStatus.Detail) + "`"));
            Assert.That(readme, Does.Contain("GameSignals.HudModel.Changed += Bind;"));
        }

        // 進行の型 (Spec・モードの状態・キーの定数) を README に並べると、型を足すたびに README も直すことになり正本が二つになるため、名前を出さずに正本の場所だけを書く。
        [Test]
        public void TheReadmeNamesNoGameFlowType()
        {
            var readme = ReadReadme();
            var named = typeof(Shooter.Core.HoldActionKeys).Assembly.GetExportedTypes()
                .Select(type => type.Name.Split('`')[0])
                .Distinct()
                .Where(name => readme.Contains("`" + name + "`", StringComparison.Ordinal))
                .OrderBy(name => name, StringComparer.Ordinal)
                .ToArray();

            Assert.That(named, Is.Empty);
        }

        [Test]
        public void TheReadmeNamesTheGrappleRopeFieldsThatExist()
        {
            var readme = ReadReadme();
            var menu = typeof(RopeSetting).GetCustomAttributes(typeof(CreateAssetMenuAttribute), false)
                .Cast<CreateAssetMenuAttribute>()
                .Single()
                .menuName;
            var fields = typeof(GrappleAbilityDefinition).GetFields(BindingFlags.Instance | BindingFlags.NonPublic)
                .Select(field => ObjectNames.NicifyVariableName(field.Name))
                .ToArray();

            Assert.That(readme, Does.Contain("**Assets > Create > " + menu.Replace("/", " > ") + "**"));
            Assert.That(readme, Does.Contain("`" + nameof(GrappleAbilityDefinition) + "`"));
            Assert.That(fields, Does.Contain("Rope Setting"));
            Assert.That(fields, Does.Contain("Hand Offset"));
            Assert.That(readme, Does.Contain("`Rope Setting`"));
            Assert.That(readme, Does.Contain("`Hand Offset`"));
        }

        [Test]
        public void TheReadmeNamesTheDamageTypeAndResistanceItemsThatExist()
        {
            var readme = ReadReadme();
            const BindingFlags fields = BindingFlags.Instance | BindingFlags.NonPublic;
            string Nicify(Type type, string field) => ObjectNames.NicifyVariableName(type.GetField(field, fields).Name);

            Assert.That(readme, Does.Contain("`Resources/" + KitTuning.DamageTypesResourcePath + ".json`"));
            Assert.That(File.Exists(AssetRoots.PhysicalPath(AssetRoots.BundledPath("Resources/" + KitTuning.DamageTypesResourcePath + ".json"))), Is.True);
            Assert.That(readme, Does.Contain("`" + Nicify(typeof(GameContent), "_damageTypesTuning") + "`"));
            Assert.That(readme, Does.Contain("`" + GameKit.Core.DamageTypeJson.DamageTypesItem + "`"));
            Assert.That(readme, Does.Contain("`" + GameKit.Core.DamageTypeJson.DefaultDamageTypeItem + "`"));
            Assert.That(readme, Does.Contain("`" + Shooter.Core.WeaponSpecJson.RoundItem + "`"));
            Assert.That(readme, Does.Contain("\"" + Shooter.Core.WeaponSpecJson.DamageTypeIdItem + "\""));
            Assert.That(readme, Does.Contain("**" + WeaponJsonImporter.MenuPath.Replace("/", " > ") + "**"));
            Assert.That(readme, Does.Contain("`" + nameof(EnemyDefinition) + "`"));
            Assert.That(readme, Does.Contain("`" + nameof(Damageable) + "`"));
            Assert.That(Nicify(typeof(EnemyDefinition), "_resistances"), Is.EqualTo("Resistances"));
            Assert.That(Nicify(typeof(Damageable), "_resistances"), Is.EqualTo("Resistances"));
            Assert.That(readme, Does.Contain("`Resistances`"));
            Assert.That(readme, Does.Contain("`" + Nicify(typeof(DamageResistanceSettings), "_damageTypeId") + "`"));
            Assert.That(readme, Does.Contain("`" + Nicify(typeof(DamageResistanceSettings), "_kind") + "`"));
            Assert.That(readme, Does.Contain("`" + Nicify(typeof(DamageResistanceSettings), "_value") + "`"));
            Assert.That(readme, Does.Contain("`" + nameof(GameKit.Core.DamageResistanceKind.Multiplier) + "`"));
            Assert.That(readme, Does.Contain("`" + nameof(GameKit.Core.DamageResistanceKind.Reduction) + "`"));
        }

        [Test]
        public void TheReadmeNamesTheDamagePartItemsThatExist()
        {
            var readme = ReadReadme();
            const BindingFlags fields = BindingFlags.Instance | BindingFlags.NonPublic;
            string Nicify(Type type, string field) => ObjectNames.NicifyVariableName(type.GetField(field, fields).Name);

            Assert.That(readme, Does.Contain("`" + nameof(EnemyDefinition) + "`"));
            Assert.That(readme, Does.Contain("`" + nameof(Damageable) + "`"));
            Assert.That(readme, Does.Contain("`" + nameof(Hitbox) + "`"));
            Assert.That(Nicify(typeof(EnemyDefinition), "_parts"), Is.EqualTo("Parts"));
            Assert.That(Nicify(typeof(Damageable), "_parts"), Is.EqualTo("Parts"));
            Assert.That(readme, Does.Contain("`Parts`"));
            Assert.That(readme, Does.Contain("`" + Nicify(typeof(DamagePartSettings), "_id") + "`"));
            Assert.That(readme, Does.Contain("`" + Nicify(typeof(DamagePartSettings), "_multiplier") + "`"));
            Assert.That(readme, Does.Contain("`" + Nicify(typeof(DamagePartSettings), "_durability") + "`"));
            Assert.That(readme, Does.Contain("`" + Nicify(typeof(DamagePartSettings), "_brokenMultiplier") + "`"));
            Assert.That(readme, Does.Contain("`" + Nicify(typeof(Hitbox), "_partId") + "`"));
            Assert.That(readme, Does.Contain("`" + Nicify(typeof(Hitbox), "_zone") + "`"));
            Assert.That(readme, Does.Contain("`" + nameof(Damageable.PartBroken) + "`"));
            Assert.That(readme, Does.Contain("`" + Damageable.LogTag + " part broken`"));
        }

        [Test]
        public void TheReadmeNamesThePartyItemsThatExist()
        {
            var readme = ReadReadme();
            const BindingFlags fields = BindingFlags.Instance | BindingFlags.NonPublic;
            string Nicify(Type type, string field) => ObjectNames.NicifyVariableName(type.GetField(field, fields).Name);
            var menu = typeof(CharacterDefinition).GetCustomAttributes(typeof(CreateAssetMenuAttribute), false)
                .Cast<CreateAssetMenuAttribute>()
                .Single()
                .menuName;

            Assert.That(readme, Does.Contain("**Assets > Create > " + menu.Replace("/", " > ") + "**"));
            foreach (var field in new[] { "_id", "_maxHealth", "_loadout", "_motorSettings", "_visualPrefab", "_bodyColor" })
            {
                Assert.That(readme, Does.Contain("**" + Nicify(typeof(CharacterDefinition), field) + "**"), field);
            }

            Assert.That(readme, Does.Contain("`" + nameof(GameContent) + "` の **" + Nicify(typeof(GameContent), "_characters") + "**"));
            Assert.That(readme, Does.Contain("**" + Nicify(typeof(GameContent), "_rosterTuning") + "**"));
            Assert.That(readme, Does.Contain("`" + GameKit.Core.RosterJson.MaxMembersItem + "`"));
            Assert.That(readme, Does.Contain("`" + GameKit.Core.RosterJson.SwapCooldownSecondsItem + "`"));
            Assert.That(readme, Does.Contain("`" + GameKit.Core.RosterJson.AutoSwapOnDownItem + "`"));
            Assert.That(readme, Does.Contain("`" + nameof(GameBootstrap) + "`"));
            Assert.That(PartySwitcher.DefaultMemberBindings, Is.EqualTo(new[] { "<Keyboard>/5", "<Keyboard>/6", "<Keyboard>/7", "<Keyboard>/8" }));
            Assert.That(PartySwitcher.DefaultNextBindings, Is.EqualTo(new[] { "<Keyboard>/p" }));
            Assert.That(readme, Does.Contain("5〜8 か P"));
            Assert.That(readme, Does.Contain("`" + PartySwitcher.LogTag + " swapped`"));
        }

        [Test]
        public void TheReadmeInstallsTheVersionsOfThePackages()
        {
            var readme = ReadReadme();
            var shooter = File.ReadAllText(AssetRoots.PhysicalPath(AssetRoots.BundledPath("package.json")));

            Assert.That(shooter, Does.Contain("\"version\": \"0.2.0\""));
            Assert.That(shooter, Does.Contain("\"com.omnistove.game-kit\": \"0.2.0\""));
            Assert.That(readme, Does.Contain("path=/Assets/kits/core#v0.2.0"));
            Assert.That(readme, Does.Contain("path=/Assets/kits/shooter#v0.2.0"));
            Assert.That(readme, Does.Not.Contain("#v0.1.0"));
        }
    }
}

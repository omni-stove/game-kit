using System;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using Shooter.Runtime;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Shooter.Tests.EditMode
{
    // 既存のアセットは欄の名前と型で参照を保存しているので、包んだ後も欄そのものは変えていないことを確かめる。
    public sealed class AssetOverrideSlotsTests
    {
        private readonly List<Object> _created = new List<Object>();

        [TearDown]
        public void TearDown()
        {
            foreach (var deployable in Object.FindObjectsByType<Deployable>(FindObjectsInactive.Include))
            {
                Object.DestroyImmediate(deployable.gameObject);
            }

            foreach (var created in _created)
            {
                if (created != null)
                {
                    Object.DestroyImmediate(created);
                }
            }

            _created.Clear();
        }

        [TestCase(typeof(DeployAbilityDefinition), "_prefab", typeof(GameObject))]
        [TestCase(typeof(DeployAbilityDefinition), "_previewPrefab", typeof(GameObject))]
        [TestCase(typeof(TurretDeployDefinition), "_basePrefab", typeof(GameObject))]
        [TestCase(typeof(TurretDeployDefinition), "_headPrefab", typeof(GameObject))]
        [TestCase(typeof(MineDeployDefinition), "_armedSound", typeof(AudioClip))]
        [TestCase(typeof(RemoteChargeDeployDefinition), "_attachedSound", typeof(AudioClip))]
        [TestCase(typeof(MeleeWeaponSettings), "_thrownPrefab", typeof(GameObject))]
        [TestCase(typeof(RiotShieldSettings), "_prefab", typeof(GameObject))]
        [TestCase(typeof(CountermeasureSettings), "_flarePrefab", typeof(GameObject))]
        [TestCase(typeof(CountermeasureSettings), "_deploySound", typeof(AudioClip))]
        [TestCase(typeof(WindUpSoundSettings), "_loop", typeof(AudioClip))]
        [TestCase(typeof(WindUpSoundSettings), "_readySound", typeof(AudioClip))]
        [TestCase(typeof(CycleSettings), "_sound", typeof(AudioClip))]
        [TestCase(typeof(ProjectileSettings), "_visual", typeof(GameObject))]
        [TestCase(typeof(ProjectileSettings), "_sound", typeof(AudioClip))]
        [TestCase(typeof(HomingSettings), "_lockingSound", typeof(AudioClip))]
        [TestCase(typeof(HomingSettings), "_lockedSound", typeof(AudioClip))]
        [TestCase(typeof(BeamSettings), "_visual", typeof(GameObject))]
        [TestCase(typeof(BeamSettings), "_sound", typeof(AudioClip))]
        [TestCase(typeof(SpraySettings), "_visual", typeof(GameObject))]
        [TestCase(typeof(SpraySettings), "_sound", typeof(AudioClip))]
        [TestCase(typeof(ExplosionSettings), "_visual", typeof(GameObject))]
        [TestCase(typeof(ExplosionSettings), "_sound", typeof(AudioClip))]
        public void TheSerializedSlotKeepsItsNameAndType(Type owner, string fieldName, Type fieldType)
        {
            var field = owner.GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic);

            Assert.That(field, Is.Not.Null, $"{owner.Name}.{fieldName} is still there");
            Assert.That(field.FieldType, Is.EqualTo(fieldType));
            Assert.That(field.GetCustomAttribute<SerializeField>(), Is.Not.Null);
        }

        [Test]
        public void TheOverridesWrapWhatTheSlotsHold()
        {
            var prefab = Track(new GameObject("Art"));
            var clip = Track(AudioClip.Create("Clip", 1, 1, 8000, false));

            var turret = Track(ScriptableObject.CreateInstance<TurretDeployDefinition>());
            turret.Prefab = prefab;
            turret.PreviewPrefab = prefab;
            turret.BasePrefab = prefab;
            turret.HeadPrefab = prefab;
            Assert.That(turret.PrefabOverride.Asset, Is.SameAs(prefab));
            Assert.That(turret.PreviewPrefabOverride.Asset, Is.SameAs(prefab));
            Assert.That(turret.BasePrefabOverride.Asset, Is.SameAs(prefab));
            Assert.That(turret.HeadPrefabOverride.Asset, Is.SameAs(prefab));

            var mine = Track(ScriptableObject.CreateInstance<MineDeployDefinition>());
            Assert.That(mine.ArmedSoundOverride.IsSet, Is.False);
            mine.ArmedSound = clip;
            Assert.That(mine.ArmedSoundOverride.Asset, Is.SameAs(clip));

            var charge = Track(ScriptableObject.CreateInstance<RemoteChargeDeployDefinition>());
            charge.AttachedSound = clip;
            Assert.That(charge.AttachedSoundOverride.Asset, Is.SameAs(clip));

            var countermeasures = new CountermeasureSettings { FlarePrefab = prefab, DeploySound = clip };
            Assert.That(countermeasures.FlarePrefabOverride.Asset, Is.SameAs(prefab));
            Assert.That(countermeasures.DeploySoundOverride.Asset, Is.SameAs(clip));

            var weapon = Track(ScriptableObject.CreateInstance<WeaponDefinition>());
            weapon.Melee.ThrownPrefab = prefab;
            weapon.Shield.Prefab = prefab;
            weapon.Projectile.Visual = prefab;
            weapon.Projectile.Sound = clip;
            Assert.That(weapon.Melee.ThrownPrefabOverride.Asset, Is.SameAs(prefab));
            Assert.That(weapon.Shield.PrefabOverride.Asset, Is.SameAs(prefab));
            Assert.That(weapon.Projectile.VisualOverride.Asset, Is.SameAs(prefab));
            Assert.That(weapon.Projectile.SoundOverride.Asset, Is.SameAs(clip));

            var windUp = new WindUpSoundSettings { Loop = clip, ReadySound = clip };
            Assert.That(windUp.LoopOverride.Asset, Is.SameAs(clip));
            Assert.That(windUp.ReadySoundOverride.Asset, Is.SameAs(clip));
            Assert.That(new CycleSettings { Sound = clip }.SoundOverride.Asset, Is.SameAs(clip));

            var homing = new HomingSettings { LockingSound = clip, LockedSound = clip };
            Assert.That(homing.LockingSoundOverride.Asset, Is.SameAs(clip));
            Assert.That(homing.LockedSoundOverride.Asset, Is.SameAs(clip));

            var beam = new BeamSettings { Visual = prefab, Sound = clip };
            Assert.That(beam.VisualOverride.Asset, Is.SameAs(prefab));
            Assert.That(beam.SoundOverride.Asset, Is.SameAs(clip));

            var spray = new SpraySettings { Visual = prefab, Sound = clip };
            Assert.That(spray.VisualOverride.Asset, Is.SameAs(prefab));
            Assert.That(spray.SoundOverride.Asset, Is.SameAs(clip));

            var explosion = new ExplosionSettings { Visual = prefab, Sound = clip };
            Assert.That(explosion.VisualOverride.Asset, Is.SameAs(prefab));
            Assert.That(explosion.SoundOverride.Asset, Is.SameAs(clip));
        }

        [Test]
        public void AnEmptyDeployPrefabPlacesThePlaceholderBox()
        {
            var shield = Track(ScriptableObject.CreateInstance<ShieldDeployDefinition>());
            shield.Id = "shield";

            var placed = shield.CreateDeployed(new Pose(Vector3.zero, Quaternion.identity), shield.ToDeploySpec());

            Assert.That(placed.transform.Find(ShieldDeployDefinition.PlateName), Is.Not.Null, "the code-built plate stands in for the prefab");
            Assert.That(placed.transform.Find("Box"), Is.Null, "the plate is built under its own name, not renamed from the box");
        }

        [Test]
        public void ADestroyedDeployPrefabAlsoPlacesThePlaceholderBox()
        {
            var shield = Track(ScriptableObject.CreateInstance<ShieldDeployDefinition>());
            shield.Id = "shield";
            var art = new GameObject("Art");
            shield.Prefab = art;
            Object.DestroyImmediate(art);

            var placed = shield.CreateDeployed(new Pose(Vector3.zero, Quaternion.identity), shield.ToDeploySpec());

            Assert.That(shield.PrefabOverride.IsSet, Is.False);
            Assert.That(placed.transform.Find(ShieldDeployDefinition.PlateName), Is.Not.Null);
        }

        [Test]
        public void ASetDeployPrefabIsCopiedInsteadOfThePlaceholder()
        {
            var shield = Track(ScriptableObject.CreateInstance<ShieldDeployDefinition>());
            shield.Id = "shield";
            var art = Track(new GameObject("Art"));
            Track(GameObject.CreatePrimitive(PrimitiveType.Cube)).transform.SetParent(art.transform, false);
            shield.Prefab = art;

            var placed = shield.CreateDeployed(new Pose(Vector3.zero, Quaternion.identity), shield.ToDeploySpec());

            Assert.That(placed.gameObject, Is.Not.SameAs(art));
            Assert.That(placed.transform.Find(ShieldDeployDefinition.PlateName), Is.Null);
            Assert.That(placed.name, Is.EqualTo("shield"));
        }

        [Test]
        public void TheTurretPlaceholderNamesTheArtPartsTheSameWithOrWithoutPrefabs()
        {
            var turret = Track(ScriptableObject.CreateInstance<TurretDeployDefinition>());
            turret.Id = "turret";

            var built = Track(turret.CreateLook());
            Assert.That(built.transform.Find(TurretDeployDefinition.BaseName), Is.Not.Null);
            Assert.That(built.transform.Find(Turret.HeadName + "/" + TurretDeployDefinition.ShellName), Is.Not.Null);

            turret.BasePrefab = Track(new GameObject("BaseArt"));
            turret.HeadPrefab = Track(new GameObject("HeadArt"));
            var fromArt = Track(turret.CreateLook());
            Assert.That(fromArt.transform.Find(TurretDeployDefinition.BaseName), Is.Not.Null);
            Assert.That(fromArt.transform.Find(Turret.HeadName + "/" + TurretDeployDefinition.ShellName), Is.Not.Null);
            Assert.That(fromArt.transform.Find(TurretDeployDefinition.BaseName).childCount, Is.EqualTo(0), "the base art is copied, not wrapped");
        }

        private T Track<T>(T created)
            where T : Object
        {
            _created.Add(created);
            return created;
        }
    }
}

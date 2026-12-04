using System;
using System.Collections.Generic;
using Shooter.Runtime;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Shooter.Tests.EditMode
{
    public sealed class WeaponSocketsTests
    {
        private readonly List<Object> _created = new List<Object>();

        [TearDown]
        public void TearDown()
        {
            for (var i = _created.Count - 1; i >= 0; i--)
            {
                if (_created[i] != null)
                {
                    Object.DestroyImmediate(_created[i]);
                }
            }

            _created.Clear();
        }

        [Test]
        public void MarkedSocketsAreFoundAnywhereUnderTheModel()
        {
            var model = Create("Rifle", null);
            var body = Create("Body", model.transform);
            var muzzle = CreateSocket("Tip", Create("Barrel", body.transform).transform, WeaponSockets.MuzzleName);
            var eject = CreateSocket("Port", body.transform, WeaponSockets.ShellEjectName);
            eject.SetActive(false);

            var sockets = new WeaponSockets(model.transform);

            Assert.That(sockets.ModelRoot, Is.SameAs(model.transform));
            Assert.That(sockets.Muzzle, Is.SameAs(muzzle.transform));
            Assert.That(sockets.ShellEject, Is.SameAs(eject.transform), "inactive sockets are found too");
        }

        [Test]
        public void TheSupportOfAnAttachmentWinsOverTheModels()
        {
            var model = Create("Rifle", null);
            var own = CreateSocket("Handguard", model.transform, WeaponSockets.SupportName);
            Assert.That(new WeaponSockets(model.transform).Support, Is.SameAs(own.transform));

            var grip = Create("Grip", model.transform);
            grip.AddComponent<WeaponAttachmentModel>();
            var held = CreateSocket("Handle", grip.transform, WeaponSockets.SupportName);
            Assert.That(new WeaponSockets(model.transform).Support, Is.SameAs(held.transform));
            Assert.That(WeaponSockets.None.Support, Is.Null);
        }

        [Test]
        public void TheMagazineIsFoundAndAnAttachmentsWinsOverTheModels()
        {
            var model = Create("Rifle", null);
            Assert.That(new WeaponSockets(model.transform).Magazine, Is.Null, "a model without the mark has no magazine socket");

            var own = CreateSocket("Mag", model.transform, WeaponSockets.MagazineName);
            Assert.That(WeaponSockets.MagazineName, Is.EqualTo("Socket_Magazine"));
            Assert.That(new WeaponSockets(model.transform).Magazine, Is.SameAs(own.transform));
            Assert.That(new WeaponSockets(model.transform).Support, Is.Null, "the magazine is not the support");

            var drum = Create("Drum", model.transform);
            drum.AddComponent<WeaponAttachmentModel>();
            var held = CreateSocket("DrumMag", drum.transform, WeaponSockets.MagazineName);
            Assert.That(new WeaponSockets(model.transform).Magazine, Is.SameAs(held.transform));
            Assert.That(WeaponSockets.None.Magazine, Is.Null);
        }

        [Test]
        public void SocketPosesFollowTheSocketTransforms()
        {
            var model = Create("Rifle", null);
            var muzzle = CreateSocket("Tip", model.transform, WeaponSockets.MuzzleName);
            muzzle.transform.SetPositionAndRotation(new Vector3(1f, 2f, 3f), Quaternion.Euler(10f, 20f, 30f));
            var eject = CreateSocket("Port", model.transform, WeaponSockets.ShellEjectName);
            eject.transform.SetPositionAndRotation(new Vector3(-1f, 0f, 4f), Quaternion.Euler(0f, 90f, 0f));
            var sockets = new WeaponSockets(model.transform);

            var muzzlePose = sockets.MuzzlePose(Vector3.zero, Vector3.forward);
            var ejectPose = sockets.ShellEjectPose(Vector3.zero, Vector3.forward);

            AssertNear(muzzlePose.position, muzzle.transform.position);
            Assert.That(Quaternion.Angle(muzzlePose.rotation, muzzle.transform.rotation), Is.LessThan(0.01f));
            AssertNear(ejectPose.position, eject.transform.position);
            Assert.That(Quaternion.Angle(ejectPose.rotation, eject.transform.rotation), Is.LessThan(0.01f));
        }

        [Test]
        public void MissingSocketsFallBackToTheDefaultOffsets()
        {
            var model = Create("Rifle", null);
            CreateSocket("Tip", model.transform, "Socket_muzzle");
            var sockets = new WeaponSockets(model.transform);

            Assert.That(sockets.Muzzle, Is.Null, "socket keys are compared case-sensitively");
            Assert.That(sockets.ShellEject, Is.Null);

            var origin = new Vector3(0f, 1.6f, 0f);
            var muzzle = sockets.MuzzlePose(origin, Vector3.forward);
            AssertNear(muzzle.position, origin + WeaponSockets.DefaultMuzzleOffset);
            AssertNear(muzzle.rotation * Vector3.forward, Vector3.forward);

            var eject = sockets.ShellEjectPose(origin, Vector3.forward);
            AssertNear(eject.position, origin + WeaponSockets.DefaultShellEjectOffset);
            AssertNear(eject.rotation * Vector3.forward, Vector3.right, "shells fly to the shooter's right");
        }

        [Test]
        public void NoModelBehavesLikeNone()
        {
            var sockets = new WeaponSockets(null);

            Assert.That(sockets.ModelRoot, Is.Null);
            Assert.That(sockets.Muzzle, Is.Null);
            AssertNear(sockets.MuzzlePose(Vector3.zero, Vector3.forward).position, WeaponSockets.None.MuzzlePose(Vector3.zero, Vector3.forward).position);
        }

        [Test]
        public void DestroyedSocketFallsBackToTheDefault()
        {
            var model = Create("Rifle", null);
            var muzzle = CreateSocket("Tip", model.transform, WeaponSockets.MuzzleName);
            muzzle.transform.position = new Vector3(9f, 9f, 9f);
            var sockets = new WeaponSockets(model.transform);

            Object.DestroyImmediate(muzzle);

            AssertNear(sockets.MuzzlePose(Vector3.zero, Vector3.forward).position, WeaponSockets.DefaultMuzzleOffset);
        }

        [Test]
        public void DefaultOffsetsTurnWithTheShotAndOnlyMoveForwardWhenShootingStraightUp()
        {
            var right = WeaponSockets.OffsetPosition(Vector3.zero, Vector3.right, WeaponSockets.DefaultMuzzleOffset);
            var offset = WeaponSockets.DefaultMuzzleOffset;
            AssertNear(right, new Vector3(offset.z, offset.y, -offset.x), "facing +X, the shooter's right is -Z");

            var up = WeaponSockets.OffsetPosition(Vector3.zero, Vector3.up, offset);
            AssertNear(up, Vector3.up * offset.z);

            var zero = WeaponSockets.OffsetPosition(Vector3.zero, Vector3.zero, offset);
            AssertNear(zero, offset, "a zero direction is treated as forward");
        }

        [Test]
        public void TheDefaultMuzzleMatchesThePresentationMuzzle()
        {
            Assert.That(WeaponPresentation.MuzzleOffset, Is.EqualTo(WeaponSockets.DefaultMuzzleOffset));
            AssertNear(
                WeaponPresentation.MuzzlePosition(Vector3.one, Vector3.left),
                WeaponSockets.None.MuzzlePose(Vector3.one, Vector3.left).position);
        }

        [Test]
        public void FindSocketRejectsAnEmptyNameAndAcceptsNoRoot()
        {
            Assert.Throws<ArgumentException>(() => WeaponSockets.FindSocket(null, string.Empty));
            Assert.That(WeaponSockets.FindSocket(null, WeaponSockets.MuzzleName), Is.Null);

            var root = CreateSocket("Gun", null, WeaponSockets.MuzzleName);
            Assert.That(WeaponSockets.FindSocket(root.transform, WeaponSockets.MuzzleName), Is.SameAs(root.transform), "the marked root itself counts");
        }

        [Test]
        public void ChildrenOnlyNamedLikeASocketAreNotFound()
        {
            var model = Create("Rifle", null);
            Create(WeaponSockets.MuzzleName, Create("Barrel", model.transform).transform);
            Create(WeaponSockets.ShellEjectName, model.transform);
            Create(WeaponSockets.SightName, model.transform);

            var sockets = new WeaponSockets(model.transform);

            Assert.That(sockets.Muzzle, Is.Null);
            Assert.That(sockets.ShellEject, Is.Null);
            Assert.That(sockets.Sight, Is.Null);
            Assert.That(WeaponSockets.FindSocket(model.transform, WeaponSockets.MuzzleName), Is.Null);
            Assert.That(WeaponSockets.FindSocket(Create(WeaponSockets.MuzzleName, null).transform, WeaponSockets.MuzzleName), Is.Null, "an unmarked root named like the socket is not one either");
        }

        [Test]
        public void MarkedSocketsAreFoundWhateverTheirNameAndWinOverNames()
        {
            var model = Create("Rifle", null);
            Create(WeaponSockets.MuzzleName, model.transform);
            var tip = Create("BarrelTip", Create("Barrel", model.transform).transform);
            WeaponSocket.Mark(tip, WeaponSockets.MuzzleName);
            var eject = Create("Port", model.transform);
            WeaponSocket.Mark(eject, WeaponSockets.ShellEjectName);

            var sockets = new WeaponSockets(model.transform);

            Assert.That(sockets.Muzzle, Is.SameAs(tip.transform), "a marked socket wins over one with the socket's name");
            Assert.That(sockets.ShellEject, Is.SameAs(eject.transform));
            Assert.That(sockets.Sight, Is.Null);
            Assert.That(WeaponSockets.FindSocket(model.transform, WeaponSockets.MuzzleName), Is.SameAs(tip.transform));
        }

        [Test]
        public void MarkedSocketInAnAttachmentWinsOverTheModelsMarkedSocket()
        {
            var model = Create("Rifle", null);
            var own = Create("Tip", model.transform);
            WeaponSocket.Mark(own, WeaponSockets.MuzzleName);
            var attachment = Create("Attachment_Muzzle", own.transform);
            attachment.AddComponent<WeaponAttachmentModel>();
            var suppressorTip = Create("SuppressorEnd", attachment.transform);
            WeaponSocket.Mark(suppressorTip, WeaponSockets.MuzzleName);

            var sockets = new WeaponSockets(model.transform);

            Assert.That(sockets.Muzzle, Is.SameAs(suppressorTip.transform));
        }

        private GameObject Create(string name, Transform parent)
        {
            var go = new GameObject(name);
            _created.Add(go);
            if (parent != null)
            {
                go.transform.SetParent(parent, false);
            }

            return go;
        }

        private GameObject CreateSocket(string name, Transform parent, string socketKey)
        {
            var go = Create(name, parent);
            WeaponSocket.Mark(go, socketKey);
            return go;
        }

        private static void AssertNear(Vector3 actual, Vector3 expected, string message = null)
        {
            Assert.That(Vector3.Distance(actual, expected), Is.LessThan(1e-4f), message ?? $"expected {expected} but was {actual}");
        }
    }
}

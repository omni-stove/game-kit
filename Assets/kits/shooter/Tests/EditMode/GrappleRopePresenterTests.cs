using System.Collections.Generic;
using GameKit.Cloth;
using Shooter.Core;
using Shooter.Runtime;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using Object = UnityEngine.Object;

namespace Shooter.Tests.EditMode
{
    // Edit Mode では LateUpdate が走らないので、Presenter の Step と Rope の Tick を呼んで進める。ViewRig が無いので、狙いは本体の正面。
    public sealed class GrappleRopePresenterTests
    {
        private const float _step = 0.02f;
        private const float _wallFaceZ = 10f;
        private const float _endTolerance = 1e-3f;

        private static readonly GameRules _on = GameRules.Default.WithActions(ActionRules.Default.WithAbilities(Abilities.On));

        private readonly List<Object> _created = new List<Object>();
        private GameObject _body;
        private PlayerController _mover;
        private AbilityHost _host;
        private GrappleRopePresenter _presenter;
        private GrappleAbilityDefinition _definition;
        private RopeSetting _ropeSetting;
        private InputAction _move;
        private InputAction _sprint;
        private InputAction _crouch;
        private InputAction _jump;

        [SetUp]
        public void SetUp()
        {
            _body = new GameObject("GrappleRopePresenterTests.Player");
            _body.transform.position = new Vector3(0f, 1f, 0f);
            var controller = _body.AddComponent<CharacterController>();
            controller.height = 2f;
            controller.radius = 0.5f;
            controller.center = Vector3.zero;
            _mover = _body.AddComponent<PlayerController>();
            var look = _body.AddComponent<FirstPersonLook>();
            _move = new InputAction("Move", InputActionType.Value, expectedControlType: "Vector2");
            _sprint = new InputAction("Sprint", InputActionType.Button);
            _crouch = new InputAction("Crouch", InputActionType.Button);
            _jump = new InputAction("Jump", InputActionType.Button);
            _mover.Initialize(controller, look, _move, _sprint, _crouch, _jump, new MotorSpec(5f, 8f, 1.2f, 20f, 0.1f, 2.5f));

            new AbilityActionInstaller().Install(_body, _on);
            _host = _body.GetComponent<AbilityHost>();
            _presenter = _body.GetComponent<GrappleRopePresenter>();

            _ropeSetting = ScriptableObject.CreateInstance<RopeSetting>();
            _ropeSetting.name = "GrappleRope";
            _created.Add(_ropeSetting);

            _definition = ScriptableObject.CreateInstance<GrappleAbilityDefinition>();
            _definition.name = "Grapple";
            _definition.Id = "grapple";
            _definition.MaxCharges = 1;
            _definition.RechargeSeconds = 10f;
            _definition.CooldownSeconds = 0f;
            _definition.WindupSeconds = 0f;
            _definition.GrabbableLayers = 1 << 0;
            _definition.RopeSetting = _ropeSetting;
            _definition.HandOffset = new Vector3(0.2f, 0.5f, 0.1f);
            _created.Add(_definition);

            var floor = PlaceBox("Floor", new Vector3(0f, -0.5f, 0f), new Vector3(60f, 1f, 60f));
            floor.layer = 0;
            for (var i = 0; i < 10 && !_mover.IsGrounded; i++)
            {
                _mover.Tick(Vector2.zero, false, false, false, _step);
            }

            PlaceWall();
            Face(Vector3.forward);
        }

        // EditMode では OnDisable が呼ばれないので、縄の NativeArray を残さないよう Hide で手放してから壊す。
        [TearDown]
        public void TearDown()
        {
            if (_presenter != null && _presenter.Rope != null)
            {
                _presenter.Rope.Hide();
            }

            _move.Dispose();
            _sprint.Dispose();
            _crouch.Dispose();
            _jump.Dispose();
            Object.DestroyImmediate(_body);
            foreach (var created in _created)
            {
                if (created != null)
                {
                    if (created is GameObject go && go.GetComponent<Rope>() != null)
                    {
                        go.GetComponent<Rope>().Hide();
                    }

                    Object.DestroyImmediate(created);
                }
            }

            _created.Clear();
        }

        [Test]
        public void TheInstallerAddsOnePresenterNextToTheHost()
        {
            new AbilityActionInstaller().Install(_body, _on);

            Assert.That(_body.GetComponents<GrappleRopePresenter>().Length, Is.EqualTo(1));
            Assert.That(_presenter, Is.Not.Null);
            Assert.That(_presenter.Host, Is.SameAs(_host));
        }

        [Test]
        public void WhileAttachedTheRopeRunsFromTheHandToTheAnchor()
        {
            _host.Equip(0, _definition);
            Assert.That(_host.TryUse(0), Is.True);
            var grapple = (GrappleAbility)_host.Ability(0);
            Assert.That(grapple.IsAttached, Is.True);

            Assert.That(_presenter.Step(), Is.True);
            var rope = _presenter.Rope;
            Assert.That(rope, Is.Not.Null);
            rope.Tick(_step);

            Assert.That(_presenter.IsShowing, Is.True);
            Assert.That(rope.transform.parent, Is.SameAs(_body.transform));
            Assert.That(rope.Setting, Is.SameAs(_ropeSetting));
            Assert.That(rope.IsShown, Is.True);
            var line = rope.Line;
            Assert.That(line.enabled, Is.True);
            Assert.That(line.positionCount, Is.EqualTo(_ropeSetting.Spec.ParticleCount));

            var hand = _body.transform.position + new Vector3(0.2f, 0.5f, 0.1f);
            AssertNear(_presenter.HandPosition(_definition), hand);
            AssertNear(line.GetPosition(0), hand);
            AssertNear(line.GetPosition(line.positionCount - 1), grapple.Anchor);
            Assert.That(grapple.Anchor.z, Is.EqualTo(_wallFaceZ).Within(_endTolerance));
        }

        [Test]
        public void TheHandTurnsWithTheBody()
        {
            Face(Vector3.right);

            var hand = _presenter.HandPosition(_definition);

            // 右を向くと、体の右 (x) は -z に、前 (z) は +x になる。
            var expected = _body.transform.position + new Vector3(0.1f, 0.5f, -0.2f);
            AssertNear(hand, expected);
        }

        [Test]
        public void LettingGoHidesTheRope()
        {
            _host.Equip(0, _definition);
            _host.TryUse(0);
            _presenter.Step();
            var rope = _presenter.Rope;
            rope.Tick(_step);
            Assert.That(rope.Line.enabled, Is.True);

            _host.Interrupt(0);

            Assert.That(((GrappleAbility)_host.Ability(0)).IsAttached, Is.False);
            Assert.That(_presenter.Step(), Is.False);
            Assert.That(_presenter.IsShowing, Is.False);
            Assert.That(rope.IsShown, Is.False);
            Assert.That(rope.IsBuilt, Is.False);
            Assert.That(rope.Line.enabled, Is.False);

            rope.Tick(_step);
            Assert.That(rope.Line.enabled, Is.False, "a hidden rope stays hidden on the next frame");
        }

        [Test]
        public void WithoutARopeSettingNoRopeIsShown()
        {
            _definition.RopeSetting = null;
            _host.Equip(0, _definition);
            _host.TryUse(0);
            Assert.That(((GrappleAbility)_host.Ability(0)).IsAttached, Is.True);

            Assert.That(_presenter.Step(), Is.False);

            Assert.That(_presenter.IsShowing, Is.False);
            Assert.That(_presenter.Rope, Is.Null);
            Assert.That(_body.GetComponentInChildren<Rope>(true), Is.Null);
        }

        [Test]
        public void BeforeTheGrappleIsUsedNoRopeIsShown()
        {
            _host.Equip(1, _definition);

            Assert.That(_presenter.Step(), Is.False);
            Assert.That(_presenter.Rope, Is.Null);
        }

        [Test]
        public void TheGrappleInTheSecondSlotDrawsItsRopeToo()
        {
            _host.Equip(1, _definition);
            _host.TryUse(1);

            Assert.That(_presenter.Step(), Is.True);
            _presenter.Rope.Tick(_step);

            AssertNear(_presenter.Rope.Line.GetPosition(0), _presenter.HandPosition(_definition));
        }

        [Test]
        public void AGivenRopeIsUsedInsteadOfMakingOne()
        {
            var holder = new GameObject("GrappleRopePresenterTests.GivenRope");
            _created.Add(holder);
            var given = holder.AddComponent<Rope>();
            _presenter.Rope = given;
            _host.Equip(0, _definition);
            _host.TryUse(0);

            _presenter.Step();

            Assert.That(_presenter.Rope, Is.SameAs(given));
            Assert.That(given.Setting, Is.SameAs(_ropeSetting));
            Assert.That(given.IsShown, Is.True);
            Assert.That(_body.GetComponentInChildren<Rope>(true), Is.Null);
        }

        [Test]
        public void AHandOffsetThatIsNotFiniteIsRefused()
        {
            Assert.Throws<System.ArgumentOutOfRangeException>(() => _definition.HandOffset = new Vector3(float.NaN, 0f, 0f));
            Assert.That(_definition.HandOffset, Is.EqualTo(new Vector3(0.2f, 0.5f, 0.1f)));

            // Inspector で入った値は setter を通らないので、シリアライズした欄を直に書き換えて装備で断られるかを見る。
            var serialized = new SerializedObject(_definition);
            serialized.FindProperty("_handOffset").vector3Value = new Vector3(0f, float.PositiveInfinity, 0f);
            serialized.ApplyModifiedPropertiesWithoutUndo();

            Assert.Throws<AbilityDefinitionException>(() => _definition.CreateAbility());
        }

        [Test]
        public void ANewDefinitionHoldsTheHandAtTheDefaultOffsetAndDrawsNoRope()
        {
            var fresh = ScriptableObject.CreateInstance<GrappleAbilityDefinition>();
            _created.Add(fresh);

            Assert.That(fresh.RopeSetting, Is.Null);
            Assert.That(fresh.HandOffset, Is.EqualTo(new Vector3(0.3f, 0.3f, 0.4f)));
            Assert.That(GrappleAbilityDefinition.DefaultHandOffset, Is.EqualTo(new Vector3(0.3f, 0.3f, 0.4f)));
        }

        private static void AssertNear(Vector3 actual, Vector3 expected)
        {
            Assert.That(Vector3.Distance(actual, expected), Is.LessThan(_endTolerance), $"expected {expected} but was {actual}");
        }

        private void PlaceWall()
        {
            var wall = PlaceBox("Wall", new Vector3(0f, 2.5f, _wallFaceZ + 1.5f), new Vector3(6f, 5f, 3f));
            wall.layer = 0;
            Physics.SyncTransforms();
        }

        private GameObject PlaceBox(string name, Vector3 center, Vector3 size)
        {
            var box = GameObject.CreatePrimitive(PrimitiveType.Cube);
            box.name = name;
            box.transform.position = center;
            box.transform.localScale = size;
            _created.Add(box);
            Physics.SyncTransforms();
            return box;
        }

        private void Face(Vector3 direction)
        {
            _body.transform.rotation = Quaternion.LookRotation(direction.normalized, Vector3.up);
            Physics.SyncTransforms();
        }
    }
}

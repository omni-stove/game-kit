using System.Reflection;
using System.Text.RegularExpressions;
using GameKit.Core;
using Shooter.Core;
using Shooter.Editor;
using Shooter.Runtime;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Shooter.Tests.EditMode
{
    // Start と Update は Edit Mode では走らないので、タグで狙う相手を探す処理 (ResolveTarget) は直接呼んで確かめる。
    public sealed class EnemyAgentTuningTests
    {
        private const string OtherTag = "Respawn";

        private static readonly MethodInfo _resolveTarget =
            typeof(EnemyAgent).GetMethod("ResolveTarget", BindingFlags.Instance | BindingFlags.NonPublic);

        private GameObject _host;
        private EnemyAgent _agent;
        private EnemyDefinition _definition;
        private WeaponDefinition _rifle;
        private GameContent _content;
        private GameObject _player;
        private GameObject _other;

        [SetUp]
        public void SetUp()
        {
            _content = ScriptableObject.CreateInstance<GameContent>();
            _content.name = "Empty";
            GameContent.Use(_content);

            _rifle = ScriptableObject.CreateInstance<WeaponDefinition>();
            _rifle.name = "Rifle";
            WeaponAssets.Configure(_rifle, TestWeapons.RifleSpec());

            _definition = ScriptableObject.CreateInstance<EnemyDefinition>();
            _definition.name = "Grunt";

            _host = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            _host.name = "Enemy";
            _agent = _host.AddComponent<EnemyAgent>();
            _agent.WeaponDefinition = _rifle;
            _agent.Id = "enemy-1";
            _host.GetComponent<Damageable>().Initialize("enemy-1", 100);
        }

        [TearDown]
        public void TearDown()
        {
            GameContent.Use(null);
            Object.DestroyImmediate(_host);
            Object.DestroyImmediate(_player);
            Object.DestroyImmediate(_other);
            Object.DestroyImmediate(_definition);
            Object.DestroyImmediate(_rifle);
            Object.DestroyImmediate(_content);
        }

        [Test]
        public void TheDefinitionsSearchIntervalAndNavigationReachTheAgent()
        {
            _definition.TargetSearchSeconds = 0.5f;
            _definition.Navigation.RepathDistance = 0.4f;
            _definition.Navigation.StuckSeconds = 3.5f;
            _definition.Navigation.SidestepRadius = 4f;
            _definition.Navigation.SidestepSeconds = 2f;
            _definition.Navigation.OffMeshRetryInterval = 0.5f;
            _agent.Definition = _definition;

            Assert.That(_agent.TryInitialize(), Is.True);

            Assert.That(_agent.TargetSearchSeconds, Is.EqualTo(0.5f));
            Assert.That(_agent.Navigation.RepathDistance, Is.EqualTo(0.4f));
            Assert.That(_agent.Navigation.StuckSeconds, Is.EqualTo(3.5f));
            Assert.That(_agent.Navigation.SidestepRadius, Is.EqualTo(4f));
            Assert.That(_agent.Navigation.SidestepSeconds, Is.EqualTo(2f));
            Assert.That(_agent.Navigation.OffMeshRetryInterval, Is.EqualTo(0.5f));
            Assert.That(_agent.Brain.Spec.TargetSearchSeconds, Is.EqualTo(0.5f));
            Assert.That(_agent.Brain.Spec.Navigation.StuckSeconds, Is.EqualTo(3.5f));
        }

        [Test]
        public void WithoutADefinitionTheDefaultsAreUsed()
        {
            Assert.That(_agent.TryInitialize(), Is.True);

            Assert.That(_agent.TargetSearchSeconds, Is.EqualTo(EnemySpec.DefaultTargetSearchSeconds));
            Assert.That(_agent.Navigation, Is.SameAs(EnemyNavigationSpec.Default));
        }

        [Test]
        public void AnAppliedSpecBringsItsSearchIntervalAndNavigation()
        {
            var navigation = new EnemyNavigationSpec(stuckSeconds: 4f, sidestepAttempts: 2);
            _agent.ApplySpec(new EnemySpec(20f, 10f, 1f, 2f, 0.5f, targetSearchSeconds: 2f, navigation: navigation));

            Assert.That(_agent.TryInitialize(), Is.True);

            Assert.That(_agent.TargetSearchSeconds, Is.EqualTo(2f));
            Assert.That(_agent.Navigation, Is.SameAs(navigation));
            Assert.That(_agent.CreateSpec().Navigation, Is.SameAs(navigation));
        }

        [Test]
        public void AChangedSpecBringsItsNavigationAfterInitializing()
        {
            Assert.That(_agent.TryInitialize(), Is.True);
            var navigation = new EnemyNavigationSpec(stuckSeconds: 5f);

            _agent.ChangeSpec(new EnemySpec(20f, 10f, 1f, 2f, 0.5f, targetSearchSeconds: 3f, navigation: navigation));

            Assert.That(_agent.TargetSearchSeconds, Is.EqualTo(3f));
            Assert.That(_agent.Navigation, Is.SameAs(navigation));
        }

        [Test]
        public void AnInvalidNavigationInTheDefinitionStopsInitializing()
        {
            _definition.Navigation.SidestepAttempts = 0;
            _agent.Definition = _definition;

            LogAssert.Expect(LogType.Error, new Regex(@"^\[AI\] id=enemy-1 の設定が不正です: .*sidestepAttempts"));
            Assert.That(_agent.TryInitialize(), Is.False);
        }

        [Test]
        public void TheDefinitionCopiesTheSearchIntervalAndNavigationFromASpec()
        {
            var navigation = new EnemyNavigationSpec(0.5f, 3f, 0.8f, 4f, 5f, 1f, 9, 2.5f, 3.5f, 0.5f);

            _definition.CopyFrom(new EnemySpec(20f, 10f, 1f, 2f, 0.5f, targetSearchSeconds: 0.75f, navigation: navigation));
            var spec = _definition.ToSpec();

            Assert.That(spec.TargetSearchSeconds, Is.EqualTo(0.75f));
            Assert.That(spec.Navigation.RepathDistance, Is.EqualTo(0.5f));
            Assert.That(spec.Navigation.StuckSeconds, Is.EqualTo(3f));
            Assert.That(spec.Navigation.StuckProgressDistance, Is.EqualTo(0.8f));
            Assert.That(spec.Navigation.StuckGoalChangeDistance, Is.EqualTo(4f));
            Assert.That(spec.Navigation.SidestepRadius, Is.EqualTo(5f));
            Assert.That(spec.Navigation.SidestepMinDistance, Is.EqualTo(1f));
            Assert.That(spec.Navigation.SidestepAttempts, Is.EqualTo(9));
            Assert.That(spec.Navigation.SidestepSeconds, Is.EqualTo(2.5f));
            Assert.That(spec.Navigation.WarpLookAhead, Is.EqualTo(3.5f));
            Assert.That(spec.Navigation.OffMeshRetryInterval, Is.EqualTo(0.5f));
        }

        [Test]
        public void ByDefaultTheEnemyTargetsThePlayerTag()
        {
            _player = Tagged("Player", GameBootstrap.PlayerTag);
            Assert.That(_agent.TargetTag, Is.EqualTo(GameBootstrap.PlayerTag));
            Assert.That(_agent.TryInitialize(), Is.True);

            LogAssert.Expect(LogType.Log, "[AI] id=enemy-1 target=Player");
            ResolveTarget();

            Assert.That(_agent.Target, Is.SameAs(_player.GetComponent<Damageable>()));
        }

        [Test]
        public void AnotherTargetTagLeavesThePlayerAlone()
        {
            _player = Tagged("Player", GameBootstrap.PlayerTag);
            _other = Tagged("Other", OtherTag);
            _agent.TargetTag = OtherTag;
            Assert.That(_agent.TryInitialize(), Is.True);

            LogAssert.Expect(LogType.Log, "[AI] id=enemy-1 target=Other");
            ResolveTarget();

            Assert.That(_agent.Target, Is.SameAs(_other.GetComponent<Damageable>()));
        }

        [Test]
        public void AnEmptyTargetTagTargetsNobody()
        {
            _player = Tagged("Player", GameBootstrap.PlayerTag);
            _agent.TargetTag = null;
            Assert.That(_agent.TargetTag, Is.Empty);
            Assert.That(_agent.TryInitialize(), Is.True);

            ResolveTarget();

            Assert.That(_agent.Target, Is.Null);
        }

        private void ResolveTarget()
        {
            _resolveTarget.Invoke(_agent, new object[] { true });
        }

        private static GameObject Tagged(string id, string tag)
        {
            var host = new GameObject(id);
            host.tag = tag;
            host.AddComponent<Damageable>().Initialize(id, 100);
            return host;
        }
    }
}

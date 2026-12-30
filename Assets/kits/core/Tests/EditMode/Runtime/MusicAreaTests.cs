using System.Collections.Generic;
using System.Text.RegularExpressions;
using GameKit.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace GameKit.Runtime.Tests
{
    // Edit Mode では OnEnable も LateUpdate も回らないので、Attach と Tick で進める。
    public sealed class MusicAreaTests
    {
        private const string Plain = "area.plain";
        private const string Town = "area.town";

        // 開いているシーンの範囲と重ならないよう、原点から離して置く。
        private static readonly Vector3 _origin = new Vector3(50000f, 0f, 0f);

        private readonly List<Object> _created = new List<Object>();
        private readonly List<MusicAreaZone> _zones = new List<MusicAreaZone>();
        private MusicCatalog _catalog;
        private AudioClip _match;
        private AudioClip _plainMusic;
        private AudioClip _townMusic;
        private MusicPlayback _playback;
        private MusicAreaFollower _follower;
        private Transform _player;

        [SetUp]
        public void SetUp()
        {
            _match = Clip("Match");
            _plainMusic = Clip("Plain");
            _townMusic = Clip("Town");
            _catalog = Track(ScriptableObject.CreateInstance<MusicCatalog>());
            _catalog.Match = _match;
            _catalog.Areas = new[] { new LookEntry<AudioClip>(Plain, _plainMusic), new LookEntry<AudioClip>(Town, _townMusic) };
            _catalog.AreaSettleSeconds = 2f;

            _playback = Track(new GameObject("Playback")).AddComponent<MusicPlayback>();
            _playback.Catalog = _catalog;
            _playback.Play(MusicCue.Match);
            _player = Track(new GameObject("Player")).transform;
            _follower = Track(new GameObject("Follower")).AddComponent<MusicAreaFollower>();
            _follower.Target = _player;
            _follower.Playback = _playback;
        }

        [TearDown]
        public void TearDown()
        {
            foreach (var zone in _zones)
            {
                if (zone != null)
                {
                    zone.Detach();
                }
            }

            _zones.Clear();
            foreach (var created in _created)
            {
                if (created != null)
                {
                    Object.DestroyImmediate(created);
                }
            }

            _created.Clear();
        }

        [Test]
        public void TheMusicFollowsThePlayerThroughTheAreas()
        {
            Zone(Plain, 0, 0f, 100f);
            Zone(Town, 1, 0f, 10f);

            MoveTo(30f);
            _follower.Tick(0f);
            Assert.That(_playback.Area, Is.EqualTo(Plain));
            Assert.That(_playback.TargetClip, Is.SameAs(_plainMusic));

            MoveTo(0f);
            _follower.Tick(0.1f);
            _follower.Tick(1f);
            Assert.That(_playback.Area, Is.EqualTo(Plain), "not settled in the town yet");
            _follower.Tick(1f);
            Assert.That(_playback.TargetClip, Is.SameAs(_townMusic));

            MoveTo(500f);
            _follower.Tick(0f);
            _follower.Tick(2f);
            Assert.That(_playback.Area, Is.Empty);
            Assert.That(_playback.TargetClip, Is.SameAs(_match));
        }

        [Test]
        public void OutsideTheMatchTheAreaFollowsWithoutAWait()
        {
            Zone(Plain, 0, 0f, 10f);
            Zone(Town, 0, 100f, 10f);
            MoveTo(0f);
            _follower.Tick(0f);
            _playback.Play(MusicCue.Menu);

            MoveTo(100f);
            _follower.Tick(0f);

            Assert.That(_playback.Area, Is.EqualTo(Town));
            _playback.Play(MusicCue.Match);
            Assert.That(_playback.TargetClip, Is.SameAs(_townMusic));
        }

        [Test]
        public void EqualPrioritiesKeepTheCurrentArea()
        {
            Zone(Plain, 0, 0f, 10f);
            Zone(Town, 0, 5f, 10f);
            var both = _origin + new Vector3(3f, 0f, 0f);

            Assert.That(MusicAreaZone.AreaAt(both, Town), Is.EqualTo(Town));
            Assert.That(MusicAreaZone.AreaAt(both, Plain), Is.EqualTo(Plain));
            Assert.That(MusicAreaZone.AreaAt(both, string.Empty), Is.EqualTo(Plain));
        }

        [Test]
        public void ADetachedZoneAndADisabledColliderHoldNobody()
        {
            var zone = Zone(Town, 0, 0f, 10f);
            Assert.That(MusicAreaZone.AreaAt(_origin, string.Empty), Is.EqualTo(Town));

            zone.GetComponent<Collider>().enabled = false;
            Assert.That(MusicAreaZone.AreaAt(_origin, string.Empty), Is.Empty);

            zone.GetComponent<Collider>().enabled = true;
            zone.Detach();
            Assert.That(MusicAreaZone.AreaAt(_origin, string.Empty), Is.Empty);
        }

        [Test]
        public void AZoneWithoutAnIdOrAShapeWarns()
        {
            LogAssert.Expect(LogType.Warning, new Regex("no area id"));
            LogAssert.Expect(LogType.Warning, new Regex("no box, sphere, capsule"));

            var zone = Track(new GameObject("Empty")).AddComponent<MusicAreaZone>();
            _zones.Add(zone);
            zone.Attach();
        }

        [Test]
        public void ReleasingTheFollowerClearsTheArea()
        {
            Zone(Town, 0, 0f, 10f);
            MoveTo(0f);
            _follower.Tick(0f);
            Assert.That(_playback.Area, Is.EqualTo(Town));

            _follower.Release();

            Assert.That(_playback.Area, Is.Empty);
            Assert.That(_playback.TargetClip, Is.SameAs(_match));
        }

        private MusicAreaZone Zone(string areaId, int priority, float x, float radius)
        {
            var holder = Track(new GameObject(areaId));
            holder.transform.position = _origin + new Vector3(x, 0f, 0f);
            var shape = holder.AddComponent<SphereCollider>();
            shape.isTrigger = true;
            shape.radius = radius;
            var zone = holder.AddComponent<MusicAreaZone>();
            zone.AreaId = areaId;
            zone.Priority = priority;
            zone.Attach();
            _zones.Add(zone);
            Physics.SyncTransforms();
            return zone;
        }

        private void MoveTo(float x)
        {
            _player.position = _origin + new Vector3(x, 0f, 0f);
        }

        private AudioClip Clip(string clipName)
        {
            return Track(AudioClip.Create("MusicAreaTests." + clipName, 441, 1, 44100, false));
        }

        private T Track<T>(T created)
            where T : Object
        {
            _created.Add(created);
            return created;
        }
    }
}

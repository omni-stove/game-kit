using System;
using System.Collections.Generic;
using GameKit.Core;
using GameKit.Runtime;
using NUnit.Framework;
using Rhythm.Core;
using Rhythm.Runtime;
using UnityEngine;
using static Rhythm.Tests.TestCharts;
using Object = UnityEngine.Object;

namespace Rhythm.Tests
{
    // 既定の Look はレーンの長さ 8 m、tuning.json の既定の scrollSpeed は 1 秒にレーン 1 本分なので、1 拍 (0.5 秒) 先のノーツは 4 m 上にある。
    public sealed class FieldTests
    {
        private const float _tolerance = 1e-4f;

        private readonly List<Object> _made = new List<Object>();
        private Field _field;

        [TearDown]
        public void TearDown()
        {
            if (_field != null)
            {
                Object.DestroyImmediate(_field.gameObject);
            }

            foreach (var made in _made)
            {
                if (made != null)
                {
                    Object.DestroyImmediate(made);
                }
            }

            _made.Clear();
        }

        [Test]
        public void ANoteIsOnTheJudgeLineAtItsBeat()
        {
            var game = GameOf(Tap("a", 1, 4.0));
            _field = Field.Create(game, new Look());

            _field.Sync(4.0);

            Assert.That(_field.TryGetNote("a", out var head, out var band), Is.True);
            Assert.That(band, Is.Null, "a tap note has no hold band");
            Assert.That(head.position.y, Is.EqualTo(_field.JudgeLine.position.y).Within(_tolerance));
            Assert.That(head.position.x, Is.EqualTo(-0.5f).Within(_tolerance), "lane 1 of 4 is half a lane left of the middle");
        }

        [Test]
        public void ANoteComesDownWithTheBeatAndTheScrollSpeed()
        {
            var game = GameOf(Tap("a", 0, 4.0));
            _field = Field.Create(game, new Look());

            _field.Sync(3.0);
            _field.TryGetNote("a", out var head, out _);
            Assert.That(head.localPosition.y, Is.EqualTo(4f).Within(_tolerance), "half a second early is half the lane up");

            _field.Sync(3.5);
            Assert.That(head.localPosition.y, Is.EqualTo(2f).Within(_tolerance));

            var faster = new Game(new Spec(scrollSpeed: 2f), game.Chart);
            Assert.That(Field.Distance(faster.Chart, 4.0, 3.5, faster.Spec.ScrollSpeed), Is.EqualTo(0.5f).Within(_tolerance));
        }

        [Test]
        public void TheDistanceFollowsSecondsAcrossATempoChange()
        {
            var tempo = new TempoMap(new[] { new TempoChange(0.0, 120.0), new TempoChange(4.0, 60.0) });
            var chart = new Chart(tempo, 4, new[] { Tap("a", 0, 6.0) });

            Assert.That(Field.Distance(chart, 6.0, 6.0, 1f), Is.EqualTo(0f));
            Assert.That(Field.Distance(chart, 6.0, 4.0, 1f), Is.EqualTo(2f).Within(_tolerance), "two beats at 60 BPM are two seconds");
            Assert.That(Field.Distance(chart, 6.0, 2.0, 1f), Is.EqualTo(3f).Within(_tolerance), "two beats at 120 BPM add one second");
        }

        [Test]
        public void ANoteBeyondTheFarEndIsNotShown()
        {
            var game = GameOf(Tap("a", 0, 8.0));
            _field = Field.Create(game, new Look());

            _field.Sync(0.0);

            Assert.That(_field.TryGetNote("a", out _, out _), Is.False);
            Assert.That(_field.ShownCount, Is.Zero);
        }

        [Test]
        public void AHitTapNoteDisappears()
        {
            var game = GameOf(Tap("a", 2, 4.0));
            _field = Field.Create(game, new Look());

            game.Press(2, 4.0);
            _field.Sync(4.0);

            Assert.That(_field.TryGetNote("a", out _, out _), Is.False);
        }

        [Test]
        public void AMissedNoteKeepsFallingPastTheLineInTheMissColor()
        {
            var game = GameOf(Tap("a", 0, 4.0));
            _field = Field.Create(game, new Look());

            game.Advance(4.3);
            _field.Sync(4.3);

            Assert.That(game.Judgments[0].IsMiss, Is.True);
            Assert.That(_field.TryGetNote("a", out var head, out _), Is.True);
            Assert.That(head.localPosition.y, Is.EqualTo(-1.2f).Within(_tolerance));
            Assert.That(head.GetComponent<StandInTint>().Color, Is.EqualTo(Field.MissColor));

            game.Advance(6.0);
            _field.Sync(6.0);
            Assert.That(_field.TryGetNote("a", out _, out _), Is.False, "far below the line it is gone");
        }

        [Test]
        public void AHoldBandStretchesToTheEndAndStaysOnTheLineWhileHeld()
        {
            var game = GameOf(Hold("h", 3, 4.0, 2.0));
            _field = Field.Create(game, new Look());

            _field.Sync(3.5);
            Assert.That(_field.TryGetNote("h", out var head, out var band), Is.True);
            Assert.That(head.localPosition.y, Is.EqualTo(2f).Within(_tolerance));
            Assert.That(band.localScale.y, Is.EqualTo(6f).Within(_tolerance), "the end is past the far end, so the band stops there");
            Assert.That(band.localPosition.y, Is.EqualTo(5f).Within(_tolerance));

            game.Press(3, 4.0);
            game.Advance(5.0);
            _field.Sync(5.0);
            Assert.That(head.localPosition.y, Is.EqualTo(0f).Within(_tolerance), "the held head stays on the line");
            Assert.That(band.localScale.y, Is.EqualTo(4f).Within(_tolerance), "one beat of hold is left");
            Assert.That(head.GetComponent<StandInTint>().Color, Is.EqualTo(Field.HoldingColor));

            game.Advance(6.0);
            _field.Sync(6.0);
            Assert.That(_field.TryGetNote("h", out _, out _), Is.False, "holding through the end finishes the note");
        }

        [Test]
        public void NotesAreReusedRatherThanMadeForEveryNote()
        {
            var notes = new ChartNote[64];
            for (var i = 0; i < notes.Length; i++)
            {
                notes[i] = Tap("n" + i, i % 4, 4.0 + i);
            }

            var game = GameOf(notes);
            _field = Field.Create(game, new Look());

            var maxShown = 0;
            for (var beat = 0.0; beat <= 72.0; beat += 0.25)
            {
                game.Advance(beat);
                _field.Sync(beat);
                maxShown = Math.Max(maxShown, _field.ShownCount);
            }

            Assert.That(maxShown, Is.GreaterThan(1));
            Assert.That(_field.PoolCount, Is.EqualTo(maxShown), "only as many pieces as were on screen at once");
            Assert.That(_field.PoolCount, Is.LessThan(notes.Length));
            Assert.That(_field.transform.Find(Field.NotesName).childCount, Is.EqualTo(_field.PoolCount));
        }

        [Test]
        public void AnEmptyLookBuildsStandInShapes()
        {
            var game = GameOf(Hold("h", 0, 1.0, 1.0));
            _field = Field.Create(game, null);

            Assert.That(_field.LaneCount, Is.EqualTo(Spec.DefaultLaneCount));
            for (var lane = 0; lane < _field.LaneCount; lane++)
            {
                AssertStandIn(_field.Lane(lane), Field.LaneColor);
            }

            AssertStandIn(_field.JudgeLine, Field.JudgeLineColor);
            Assert.That(_field.JudgeLine.localScale.x, Is.EqualTo(Look.DefaultLaneWidth * Spec.DefaultLaneCount).Within(_tolerance));

            _field.Sync(0.5);
            _field.TryGetNote("h", out var head, out var band);
            AssertStandIn(head, Field.NoteColor);
            AssertStandIn(band, Field.BandColor);
            Assert.That(head.localScale.y, Is.EqualTo(Look.DefaultNoteHeight).Within(_tolerance));
        }

        [Test]
        public void SwappedPrefabsAreUsedAndKeepTheirOwnScale()
        {
            var note = Prefab("CustomNote", new Vector3(2f, 1f, 1f));
            var lane = Prefab("CustomLane", Vector3.one);
            var game = GameOf(Tap("a", 0, 1.0));
            _field = Field.Create(game, new Look(lane: lane, note: note));

            _field.Sync(1.0);
            _field.TryGetNote("a", out var head, out _);

            Assert.That(head.name, Is.EqualTo(Field.HeadName));
            Assert.That(head.GetComponent<StandInTint>(), Is.Null, "a swapped prefab is not tinted");
            Assert.That(head.GetComponent<MeshFilter>(), Is.Null);
            Assert.That(head.localScale.x, Is.EqualTo(2f * Look.DefaultLaneWidth * Field.NoteFill).Within(_tolerance));
            Assert.That(_field.Lane(0).GetComponent<StandInTint>(), Is.Null);
            AssertStandIn(_field.JudgeLine, Field.JudgeLineColor);
        }

        [Test]
        public void BindingANewGameClearsTheOldNotes()
        {
            var first = GameOf(Tap("a", 0, 1.0));
            _field = Field.Create(first, new Look());
            _field.Sync(1.0);
            Assert.That(_field.ShownCount, Is.EqualTo(1));

            var second = GameOf(Tap("b", 1, 1.0));
            second.Press(1, 1.0);
            _field.Bind(second);
            _field.Sync(1.0);

            Assert.That(_field.TryGetNote("a", out _, out _), Is.False);
            Assert.That(_field.TryGetNote("b", out _, out _), Is.False, "a note judged before the bind is not drawn");

            first.Advance(10.0);
            Assert.That(_field.ShownCount, Is.Zero, "the old game no longer reaches the field");
        }

        [Test]
        public void RefusesWhatItCannotDraw()
        {
            var game = GameOf(Tap("a", 0, 1.0));
            Assert.Throws<ArgumentNullException>(() => Field.Create(null, new Look()));
            Assert.Throws<ArgumentException>(() => Field.Create(game, new Look(laneLength: 0f)));
            Assert.Throws<ArgumentException>(() => Field.Create(game, new Look(noteHeight: float.NaN)));

            _field = Field.Create(game, new Look());
            var twoLanes = new Game(new Spec(laneCount: 2), new Chart(Tempo, 2, new[] { Tap("b", 0, 1.0) }));
            Assert.That(_field.Fits(twoLanes), Is.False);
            Assert.Throws<ArgumentException>(() => _field.Bind(twoLanes));
            Assert.Throws<ArgumentOutOfRangeException>(() => _field.LaneX(4));
        }

        [Test]
        public void TheCameraSeesEveryLane()
        {
            var game = GameOf(Tap("a", 0, 1.0));
            _field = Field.Create(game, new Look());
            var camera = Track(new GameObject("Camera")).AddComponent<Camera>();

            Field.Frame(camera, _field);

            Assert.That(camera.orthographic, Is.True);
            Assert.That(camera.orthographicSize * 2f, Is.GreaterThanOrEqualTo(_field.LaneLength));
            Assert.That(camera.transform.position.z, Is.LessThan(0f));
        }

        private static void AssertStandIn(Transform body, Color color)
        {
            Assert.That(body, Is.Not.Null);
            Assert.That(body.GetComponent<MeshFilter>().sharedMesh, Is.SameAs(StandInShapes.Quad()), body.name);
            Assert.That(body.GetComponent<StandInTint>().Color, Is.EqualTo(color), body.name);
        }

        private GameObject Prefab(string name, Vector3 scale)
        {
            var prefab = Track(new GameObject(name));
            prefab.transform.localScale = scale;
            return prefab;
        }

        private GameObject Track(GameObject made)
        {
            _made.Add(made);
            return made;
        }
    }
}

using System.Collections.Generic;
using GameKit.Core;
using NUnit.Framework;
using Shooter.Core;
using Shooter.NetV2;
using Shooter.Protocol;
using Shooter.Runtime;
using UnityEngine;

namespace Shooter.Net.Tests
{
    public sealed class NetV2ZonePartTests
    {
        private readonly List<Object> _created = new List<Object>();
        private NetV2ZonePart _part;

        [TearDown]
        public void TearDown()
        {
            _part?.Dispose();
            _part = null;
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
        public void TheNextRingUsesTheLooksNextBoundaryMaterial()
        {
            var look = Look();
            var next = new Material(Shader.Find("Hidden/InternalErrorShader")) { name = "Next" };
            _created.Add(next);
            look.NextBoundaryMaterial = next;
            _part = new NetV2ZonePart(() => look);

            _part.Apply(ShrinkingSnapshot());

            Assert.That(_part.NextBoundary.GetComponent<Renderer>().sharedMaterial, Is.SameAs(next));
            Assert.That(_part.CurrentBoundary.GetComponent<Renderer>().sharedMaterial, Is.Not.SameAs(next), "the current ring keeps its own look");
        }

        [Test]
        public void WithoutANextMaterialTheNextRingUsesTheBoundaryMaterial()
        {
            var look = Look();
            var boundary = new Material(Shader.Find("Hidden/InternalErrorShader")) { name = "Boundary" };
            _created.Add(boundary);
            look.BoundaryMaterial = boundary;
            _part = new NetV2ZonePart(() => look);

            _part.Apply(ShrinkingSnapshot());

            Assert.That(_part.NextBoundary.GetComponent<Renderer>().sharedMaterial, Is.SameAs(boundary));
        }

        [Test]
        public void WithoutAnyMaterialTheNextRingIsPaintedWhite()
        {
            _part = new NetV2ZonePart(() => null);

            _part.Apply(ShrinkingSnapshot());

            var color = _part.NextBoundary.GetComponent<Renderer>().sharedMaterial.color;
            Assert.That(color.r, Is.EqualTo(NetV2ZonePart.DefaultNextBoundaryColor.r));
            Assert.That(color.g, Is.EqualTo(NetV2ZonePart.DefaultNextBoundaryColor.g));
            Assert.That(color.b, Is.EqualTo(NetV2ZonePart.DefaultNextBoundaryColor.b));
        }

        private ShrinkingZone Look()
        {
            var go = new GameObject("ZoneLook");
            _created.Add(go);
            return go.AddComponent<ShrinkingZone>();
        }

        private static SnapshotMessage ShrinkingSnapshot()
        {
            var snapshot = new SnapshotMessage();
            snapshot.Match.Objective = MatchObjective.BattleRoyale;
            snapshot.Match.State = GameModeState.Playing;
            snapshot.Match.ZonePhase = 1;
            snapshot.Match.ZoneCenter = new System.Numerics.Vector2(3f, 4f);
            snapshot.Match.ZoneRadius = 40f;
            snapshot.Match.NextZoneCenter = new System.Numerics.Vector2(3f, 4f);
            snapshot.Match.NextZoneRadius = 20f;
            return snapshot;
        }
    }
}

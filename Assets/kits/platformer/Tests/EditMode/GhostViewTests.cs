using System.Collections.Generic;
using NUnit.Framework;
using Platformer.Core;
using Platformer.Runtime;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace Platformer.Tests
{
    public sealed class GhostViewTests
    {
        private readonly List<Object> _made = new List<Object>();

        [TearDown]
        public void TearDown()
        {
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
        public void WithNoGhostPrefabTheStandInIsATranslucentCopyOfThePlayerBox()
        {
            var view = Make(new Look());

            Assert.That(view.IsStandIn, Is.True);
            Assert.That(view.Body.name, Is.EqualTo(GhostView.BodyName));
            Assert.That(view.Body.Find(GhostView.ShapeName), Is.Not.Null);
            Assert.That(view.Body.Find(GhostView.FacingName), Is.Not.Null);
            Assert.That(view.Body.GetComponentsInChildren<Collider>(true), Is.Empty, "the ghost touches nothing");
            Assert.That(GhostView.StandInColor.a, Is.EqualTo(GhostView.StandInAlpha).And.LessThan(1f));
            if (view.StandInMaterial != null)
            {
                Assert.That(view.StandInMaterial.renderQueue, Is.EqualTo((int)RenderQueue.Transparent));
                Assert.That(view.StandInMaterial, Is.Not.SameAs(GameKit.Runtime.StandInShapes.UnlitMaterial(null)), "the shared stand-in material is left as it is");
            }

            Assert.That(view.IsShown, Is.False, "hidden until it is synced to a game");
        }

        [Test]
        public void AGhostPrefabIsUsedInsteadOfTheStandIn()
        {
            var prefab = new GameObject("CustomGhost");
            _made.Add(prefab);

            var view = Make(new Look(ghost: prefab));

            Assert.That(view.IsStandIn, Is.False);
            Assert.That(view.StandInMaterial, Is.Null);
            Assert.That(view.Body.name, Is.EqualTo(GhostView.BodyName));
            Assert.That(view.Body.gameObject, Is.Not.SameAs(prefab));
        }

        [Test]
        public void TheGhostIsPlacedAtItsFeetOnlyInThePlayersRoom()
        {
            var view = Make(new Look());
            var content = Content.Default;
            var replay = new GameKit.Core.InputReplayRecorder<InputFrame>(
                new GameKit.Core.InputReplayHeader(RunRecorder.KitId, 0, content.Spec.StepsPerSecond, 0, System.DateTime.UtcNow),
                InputFrameBytes.Size,
                InputFrameBytes.Write);
            replay.Record(InputFrame.None);
            var ghost = new GhostRun(content, replay.Finish(0));
            var player = new Game(content);

            view.Sync(ghost, player);

            Assert.That(view.IsShown, Is.True);
            var feet = ghost.Game.Player.Body.Feet;
            Assert.That(view.transform.localPosition, Is.EqualTo(new Vector3(feet.X, feet.Y, GhostView.Depth)));

            view.Sync(null, player);
            Assert.That(view.IsShown, Is.False);
        }

        private GhostView Make(Look look)
        {
            var view = GhostView.Create(look, Spec.Default);
            _made.Add(view.gameObject);
            return view;
        }
    }
}

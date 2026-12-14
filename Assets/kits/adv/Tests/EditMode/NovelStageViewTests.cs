using System;
using System.Collections.Generic;
using Adv.Core;
using Adv.Runtime;
using GameKit.Runtime;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Adv.Tests
{
    public sealed class NovelStageViewTests
    {
        private const float Tolerance = 1e-4f;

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
        public void APortraitSlidesInOverTheConfiguredSeconds()
        {
            var view = View(new Look(portraitSlide: 2f, portraitEnterSeconds: 0.5f, viewHeight: 10f));

            view.ShowPortrait(NovelCastChange.Entered, "detective", "calm");

            Assert.That(view.PortraitShown, Is.Zero);
            Assert.That(view.IsPortraitMoving, Is.True);
            Assert.That(view.Portrait.transform.localPosition.x, Is.EqualTo(2f).Within(Tolerance));
            Assert.That(view.Portrait.transform.localPosition.y, Is.EqualTo(-5f).Within(Tolerance), "the feet stand on the bottom edge");

            view.Animate(0.25f);
            Assert.That(view.PortraitShown, Is.EqualTo(0.5f).Within(Tolerance));
            Assert.That(view.Portrait.transform.localPosition.x, Is.EqualTo(1f).Within(Tolerance));

            view.Animate(0.25f);
            Assert.That(view.PortraitShown, Is.EqualTo(1f));
            Assert.That(view.IsPortraitMoving, Is.False);
            Assert.That(view.Portrait.transform.localPosition.x, Is.EqualTo(0f).Within(Tolerance));
        }

        [Test]
        public void APortraitLeavesOverTheConfiguredSecondsAndIsRemoved()
        {
            var view = View(new Look(portraitEnterSeconds: 0f, portraitExitSeconds: 0.4f));
            view.ShowPortrait(NovelCastChange.Entered, "detective", "calm");
            Assert.That(view.PortraitShown, Is.EqualTo(1f), "no enter time shows it at once");

            view.ShowPortrait(NovelCastChange.Exited, string.Empty, string.Empty);
            view.Animate(0.2f);
            Assert.That(view.Portrait, Is.Not.Null);
            Assert.That(view.PortraitShown, Is.EqualTo(0.5f).Within(Tolerance));

            view.Animate(0.2f);
            Assert.That(view.Portrait, Is.Null);
            Assert.That(view.CharacterId, Is.Empty);
        }

        [Test]
        public void NoExitTimeRemovesThePortraitAtOnce()
        {
            var view = View(new Look(portraitExitSeconds: 0f));
            view.ShowPortrait(NovelCastChange.Entered, "detective", "calm");

            view.HidePortrait();

            Assert.That(view.Portrait, Is.Null);
        }

        [Test]
        public void ChangingTheExpressionKeepsHowFarThePortraitHasCome()
        {
            var view = View(new Look(portraitEnterSeconds: 1f));
            view.ShowPortrait(NovelCastChange.Entered, "detective", "calm");
            view.Animate(0.5f);
            var before = view.Portrait;

            view.ShowPortrait(NovelCastChange.Expression, "detective", "surprised");

            Assert.That(view.Portrait, Is.Not.SameAs(before));
            Assert.That(view.ExpressionId, Is.EqualTo("surprised"));
            Assert.That(view.PortraitShown, Is.EqualTo(0.5f).Within(Tolerance));
        }

        [Test]
        public void APortraitSpriteIsUsedAndScaledToThePortraitHeight()
        {
            var sprite = MakeSprite(4, 8);
            var view = View(new Look(portraits: new[] { new ExpressionLookEntry<Sprite>("detective", sprite, "calm") }, portraitHeight: 6f));

            view.ShowPortrait(NovelCastChange.Entered, "detective", "calm");

            var renderer = view.Portrait.GetComponent<SpriteRenderer>();
            Assert.That(renderer, Is.Not.Null);
            Assert.That(renderer.sprite, Is.SameAs(sprite));
            Assert.That(renderer.color.a, Is.Zero, "a sprite fades in with the slide");
            Assert.That(view.Portrait.transform.localScale.y * sprite.bounds.size.y, Is.EqualTo(6f).Within(Tolerance));
        }

        [Test]
        public void AnEmptyLookBuildsStandInsColouredById()
        {
            var view = View(new Look(viewHeight: 10f));
            view.Fit(2f);

            view.ShowPlace("cellar");
            view.ShowPortrait(NovelCastChange.Entered, "detective", "calm");

            Assert.That(view.Background.GetComponent<StandInTint>(), Is.Not.Null);
            Assert.That(view.Background.transform.localScale.x, Is.EqualTo(20f).Within(Tolerance), "the stand-in fills the width of the view");
            Assert.That(view.Background.transform.localScale.y, Is.EqualTo(10f).Within(Tolerance));
            Assert.That(view.Portrait.GetComponentInChildren<StandInTint>(), Is.Not.Null);
            Assert.That(view.Background.GetComponent<StandInTint>().Color, Is.EqualTo(StandInShapes.IdColor("cellar", 0.25f, 0.55f)));
            Assert.That(StandInShapes.IdColor("cellar", 0.3f, 0.5f), Is.Not.EqualTo(StandInShapes.IdColor("hall", 0.3f, 0.5f)));
        }

        [Test]
        public void ShowingAnotherPlaceReplacesTheBackgroundAndAnEmptyIdRemovesIt()
        {
            var view = View(new Look());
            view.ShowPlace("cellar");
            var cellar = view.Background;

            view.ShowPlace("cellar");
            Assert.That(view.Background, Is.SameAs(cellar), "the same place is not rebuilt");

            view.ShowPlace("hall");
            Assert.That(view.Background, Is.Not.SameAs(cellar));
            Assert.That(view.PlaceId, Is.EqualTo("hall"));

            view.ShowPlace(string.Empty);
            Assert.That(view.Background, Is.Null);
        }

        [Test]
        public void TheLayersAreOrderedByDepth()
        {
            var view = View(new Look());
            view.ShowPlace("cellar");
            view.ShowPortrait(NovelCastChange.Entered, "detective", "calm");
            view.ShowEvidence("knife");

            Assert.That(view.Background.transform.localPosition.z, Is.GreaterThan(view.Portrait.transform.localPosition.z));
            Assert.That(view.Portrait.transform.localPosition.z, Is.GreaterThan(view.EvidenceIcon.transform.localPosition.z));
        }

        [Test]
        public void TheEvidenceIconStaysForTheConfiguredSeconds()
        {
            var view = View(new Look(evidenceShowSeconds: 1f));

            view.ShowEvidence("knife");
            view.Animate(0.5f);
            Assert.That(view.EvidenceIcon, Is.Not.Null);
            Assert.That(view.EvidenceId, Is.EqualTo("knife"));

            view.Animate(0.5f);
            Assert.That(view.EvidenceIcon, Is.Null);
            Assert.That(view.EvidenceId, Is.Empty);
        }

        [Test]
        public void AimPutsAnOrthographicCameraInFrontOfTheStage()
        {
            var view = View(new Look(viewHeight: 12f));
            var camera = new GameObject("Camera").AddComponent<Camera>();
            _made.Add(camera.gameObject);

            view.Aim(camera);

            Assert.That(camera.orthographic, Is.True);
            Assert.That(camera.orthographicSize, Is.EqualTo(6f));
            Assert.That(camera.transform.position.z, Is.EqualTo(view.transform.position.z - NovelStageView.CameraDistance).Within(Tolerance));
        }

        [Test]
        public void RefusesWhatItCannotShow()
        {
            var view = View(new Look());

            Assert.Throws<ArgumentException>(() => view.ShowPortrait(NovelCastChange.Entered, string.Empty, "calm"));
            Assert.Throws<ArgumentException>(() => view.ShowEvidence(string.Empty));
            Assert.Throws<ArgumentOutOfRangeException>(() => view.Animate(-1f));
            Assert.Throws<ArgumentNullException>(() => view.Use(null));
            Assert.Throws<ArgumentNullException>(() => view.Aim(null));
        }

        private NovelStageView View(Look look)
        {
            var view = NovelStageView.Create(null, look);
            _made.Add(view.gameObject);
            return view;
        }

        private Sprite MakeSprite(int width, int height)
        {
            var texture = new Texture2D(width, height);
            _made.Add(texture);
            var sprite = Sprite.Create(texture, new Rect(0f, 0f, width, height), new Vector2(0.5f, 0f), 1f);
            _made.Add(sprite);
            return sprite;
        }
    }
}

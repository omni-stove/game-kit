using System.Collections.Generic;
using Adv.Runtime;
using GameKit.Runtime;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Adv.Tests
{
    public sealed class LookTests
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
        public void ABackgroundIsFoundByPlaceIdOrFallsBackToTheDefault()
        {
            var fallback = MakeSprite();
            var cellar = MakeSprite();
            var look = new Look(background: fallback, places: new[] { new LookEntry<Sprite>("cellar", cellar) });

            Assert.That(look.BackgroundSprite("cellar"), Is.SameAs(cellar));
            Assert.That(look.BackgroundSprite("hall"), Is.SameAs(fallback));
            Assert.That(new Look().BackgroundSprite("cellar"), Is.Null, "an empty look builds a stand-in");
        }

        [Test]
        public void APortraitIsFoundByCharacterAndExpressionOrByTheCharacterAlone()
        {
            var calm = MakeSprite();
            var any = MakeSprite();
            var look = new Look(portraits: new[]
            {
                new ExpressionLookEntry<Sprite>("detective", calm, "calm"),
                new ExpressionLookEntry<Sprite>("detective", any),
            });

            Assert.That(look.PortraitSprite("detective", "calm"), Is.SameAs(calm));
            Assert.That(look.PortraitSprite("detective", "surprised"), Is.SameAs(any));
            Assert.That(look.PortraitSprite("witness", "calm"), Is.Null);
            Assert.That(look.PortraitSprite(string.Empty, "calm"), Is.Null);
        }

        [Test]
        public void AnEntryWithoutASpriteIsSkipped()
        {
            var knife = MakeSprite();
            var look = new Look(evidence: new[] { new LookEntry<Sprite>("knife", null), new LookEntry<Sprite>("knife", knife) });

            Assert.That(look.EvidenceSprite("knife"), Is.SameAs(knife));
            Assert.That(look.EvidenceSprite("letter"), Is.Null);
        }

        [Test]
        public void APortraitWithoutASpriteFallsBackToTheCharacterAlone()
        {
            var any = MakeSprite();
            var look = new Look(portraits: new[]
            {
                new ExpressionLookEntry<Sprite>("detective", null, "calm"),
                new ExpressionLookEntry<Sprite>("detective", any),
            });

            Assert.That(look.PortraitSprite("detective", "calm"), Is.SameAs(any));
            Assert.That(look.PortraitSprite("detective", null), Is.SameAs(any), "no expression reads as the empty one");
        }

        [Test]
        public void ValuesThatCannotBeUsedFallBack()
        {
            var look = new Look(
                viewHeight: 0f,
                portraitHeight: float.NaN,
                portraitSlide: -1f,
                portraitEnterSeconds: -1f,
                portraitExitSeconds: float.PositiveInfinity,
                evidenceIconSize: -2f,
                evidenceShowSeconds: float.NaN);

            Assert.That(look.ViewHeight, Is.EqualTo(Look.DefaultViewHeight));
            Assert.That(look.PortraitHeight, Is.EqualTo(Look.DefaultPortraitHeight));
            Assert.That(look.PortraitSlide, Is.Zero);
            Assert.That(look.PortraitEnterSeconds, Is.Zero);
            Assert.That(look.PortraitExitSeconds, Is.Zero);
            Assert.That(look.EvidenceIconSize, Is.EqualTo(Look.DefaultEvidenceIconSize));
            Assert.That(look.EvidenceShowSeconds, Is.Zero);
        }

        [Test]
        public void TheDefaultsAreUsedWhenNothingIsSet()
        {
            var look = new Look();

            Assert.That(look.PortraitEnterSeconds, Is.EqualTo(Look.DefaultPortraitEnterSeconds));
            Assert.That(look.PortraitExitSeconds, Is.EqualTo(Look.DefaultPortraitExitSeconds));
            Assert.That(look.EvidenceShowSeconds, Is.EqualTo(Look.DefaultEvidenceShowSeconds));
        }

        private Sprite MakeSprite()
        {
            var texture = new Texture2D(2, 2);
            _made.Add(texture);
            var sprite = Sprite.Create(texture, new Rect(0f, 0f, 2f, 2f), new Vector2(0.5f, 0.5f), 1f);
            _made.Add(sprite);
            return sprite;
        }
    }
}

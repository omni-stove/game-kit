using System;
using GameKit.Core;
using NUnit.Framework;
using Shooter.Runtime;
using UnityEngine.UIElements;

namespace Shooter.Tests.EditMode
{
    // パネルに付けない木では USS が解かれないので、元の大きさはコードが入れた大きさ (style.fontSize) で与える。
    public sealed class DemoTextScaleTests
    {
        [Test]
        public void TextIsScaledFromItsOriginalSizeAndGoesBackAtOneHundredPercent()
        {
            var label = Sized(new Label("HP"), 20f);

            Assert.That(DemoTextScale.ApplyTo(label, 1.5f), Is.True);
            Assert.That(label.style.fontSize.value.value, Is.EqualTo(30f));
            Assert.That(DemoTextScale.TryGetOriginalSize(label, out var original), Is.True);
            Assert.That(original, Is.EqualTo(20f));

            DemoTextScale.ApplyTo(label, 2f);

            Assert.That(label.style.fontSize.value.value, Is.EqualTo(40f), "the scale is from the original, not from the last size");

            DemoTextScale.ApplyTo(label, 1f);

            Assert.That(label.style.fontSize.value.value, Is.EqualTo(20f), "the size code set is given back");
            Assert.That(DemoTextScale.TryGetOriginalSize(label, out _), Is.False);
        }

        [Test]
        public void TextAtOneHundredPercentIsLeftAlone()
        {
            var label = new Label("HP");

            Assert.That(DemoTextScale.ApplyTo(label, 1f), Is.True);
            Assert.That(label.style.fontSize.keyword, Is.EqualTo(StyleKeyword.Null));
            Assert.That(DemoTextScale.TryGetOriginalSize(label, out _), Is.False);
        }

        [Test]
        public void TextNotYetLaidOutWaitsForTheNextPass()
        {
            var label = new Label("HP");

            Assert.That(DemoTextScale.ApplyTo(label, 1.5f), Is.False);
            Assert.That(label.style.fontSize.keyword, Is.EqualTo(StyleKeyword.Null), "the USS size is not overwritten with a guess");
        }

        [Test]
        public void SubtitleLinesFollowTheSubtitleSizeAndOtherTextTheTextScale()
        {
            var accessibility = AccessibilitySettings.Default
                .With(AccessibilityValue.SubtitleSize, 150)
                .With(AccessibilityValue.TextScale, 125);
            var root = new VisualElement();
            var caption = Sized(new Label("弾薬"), 16f);
            var button = Sized(new Button { text = "戻る" }, 20f);
            var subtitle = Sized(new Label("[銃声 正面]"), 28f);
            subtitle.AddToClassList(SubtitleView.LineClass);
            root.Add(caption);
            root.Add(button);
            root.Add(subtitle);

            Assert.That(DemoTextScale.ScaleOf(caption, accessibility), Is.EqualTo(1.25f));
            Assert.That(DemoTextScale.ScaleOf(subtitle, accessibility), Is.EqualTo(1.5f));

            DemoTextScale.Apply(root, accessibility);

            Assert.That(caption.style.fontSize.value.value, Is.EqualTo(20f));
            Assert.That(button.style.fontSize.value.value, Is.EqualTo(25f));
            Assert.That(subtitle.style.fontSize.value.value, Is.EqualTo(42f), "the text scale is not stacked on the subtitle size");

            DemoTextScale.Apply(root, AccessibilitySettings.Default);

            Assert.That(caption.style.fontSize.value.value, Is.EqualTo(16f));
            Assert.That(button.style.fontSize.value.value, Is.EqualTo(20f));
            Assert.That(subtitle.style.fontSize.value.value, Is.EqualTo(28f));
        }

        [Test]
        public void ApplyingTheSameScaleAgainKeepsTheSize()
        {
            var label = Sized(new Label("HP"), 18f);

            DemoTextScale.ApplyTo(label, 2f);
            DemoTextScale.ApplyTo(label, 2f);

            Assert.That(label.style.fontSize.value.value, Is.EqualTo(36f));
        }

        [Test]
        public void BadArgumentsAreRejected()
        {
            var label = Sized(new Label("HP"), 18f);

            Assert.Throws<ArgumentNullException>(() => DemoTextScale.ApplyTo(null, 1f));
            Assert.Throws<ArgumentOutOfRangeException>(() => DemoTextScale.ApplyTo(label, 0f));
            Assert.Throws<ArgumentOutOfRangeException>(() => DemoTextScale.ApplyTo(label, float.NaN));
            Assert.Throws<ArgumentOutOfRangeException>(() => DemoTextScale.ApplyTo(label, float.PositiveInfinity));
            Assert.Throws<ArgumentNullException>(() => DemoTextScale.Apply(null, AccessibilitySettings.Default));
            Assert.Throws<ArgumentNullException>(() => DemoTextScale.Apply(new VisualElement(), null));
            Assert.Throws<ArgumentNullException>(() => DemoTextScale.ScaleOf(null, AccessibilitySettings.Default));
            Assert.Throws<ArgumentNullException>(() => DemoTextScale.ScaleOf(label, null));
            Assert.Throws<ArgumentNullException>(() => DemoTextScale.Follow(null));
            Assert.Throws<ArgumentNullException>(() => DemoTextScale.ApplyWhenLaidOut(null));
            Assert.That(label.style.fontSize.value.value, Is.EqualTo(18f));
        }

        private static T Sized<T>(T element, float size)
            where T : TextElement
        {
            element.style.fontSize = size;
            return element;
        }
    }
}

using NUnit.Framework;

namespace GameKit.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class VoiceTextTests
    {
        [TestCase("アルファ、北の橋へ。", "あるふぁ北の橋へ")]
        [TestCase("ｱﾙﾌｧ 北の橋へ!", "あるふぁ北の橋へ")]
        [TestCase("ｶﾞｲﾄﾞ", "がいど")]
        [TestCase("ﾊﾟﾊﾟ", "ぱぱ")]
        [TestCase("ＡＢＣ　１２", "abc12")]
        [TestCase("Go to the Bridge.", "gotothebridge")]
        [TestCase("第二十三班", "第23班")]
        [TestCase("百五", "105")]
        [TestCase("十", "10")]
        [TestCase("二〇二六", "2026")]
        [TestCase("三万二千", "32000")]
        [TestCase("千葉", "千葉")]
        [TestCase("アルファ二、十二番倉庫へ", "あるふぁ2" + "12番倉庫へ")]
        [TestCase("アルファ二、十番倉庫へ", "あるふぁ2" + "10番倉庫へ")]
        [TestCase("「ブラボー」・前進！？", "ぶらぼー前進")]
        public void NormalizeFoldsWidthKanaNumeralsAndPunctuation(string text, string expected)
        {
            Assert.That(VoiceText.Normalize(text), Is.EqualTo(expected));
        }

        [Test]
        public void ASameStringIsFullySimilar()
        {
            Assert.That(VoiceText.Similarity("あるふぁ", "あるふぁ", 0.5f), Is.EqualTo(1f));
        }

        [Test]
        public void AnExtraLetterLowersTheSimilarityByItsShare()
        {
            Assert.That(VoiceText.Similarity("あるふぁ", "あるふぁ1", 0.5f), Is.EqualTo(0.8f).Within(0.0001f));
        }

        [Test]
        public void ADroppedLongVowelCostsLikeANearSound()
        {
            Assert.That(VoiceText.Similarity("あるふぁー", "あるふぁ", 0.5f), Is.EqualTo(0.9f).Within(0.0001f));
        }

        [Test]
        public void AVoicedKanaIsNearItsPlainKana()
        {
            Assert.That(VoiceText.Similarity("ばし", "はし", 0.5f), Is.EqualTo(0.75f).Within(0.0001f));
            Assert.That(VoiceText.Similarity("ばし", "はし", 1f), Is.EqualTo(0.5f).Within(0.0001f));
        }

        [Test]
        public void UnrelatedWordsAreNotSimilar()
        {
            Assert.That(VoiceText.Similarity("あるふぁ", "ぶらぼー", 0.5f), Is.LessThan(0.5f));
        }
    }
}

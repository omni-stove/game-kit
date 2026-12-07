using GameKit.World;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class BoxContactsTests
    {
        [Test]
        public void AboveAndBelowShareTheirValuesWithTheCapsule()
        {
            Assert.That((int)BoxContacts.Above, Is.EqualTo((int)CapsuleContacts.Above));
            Assert.That((int)BoxContacts.Below, Is.EqualTo((int)CapsuleContacts.Below));
        }

        [Test]
        public void TheSidesAreTheFourWallsAndNothingElse()
        {
            Assert.That(BoxContacts.Sides, Is.EqualTo(BoxContacts.Left | BoxContacts.Right | BoxContacts.Back | BoxContacts.Front));
            Assert.That(BoxContacts.Sides & (BoxContacts.Above | BoxContacts.Below), Is.EqualTo(BoxContacts.None));
        }

        [Test]
        public void EveryFaceHasItsOwnFlag()
        {
            var faces = new[] { BoxContacts.Above, BoxContacts.Below, BoxContacts.Left, BoxContacts.Right, BoxContacts.Back, BoxContacts.Front };
            var seen = BoxContacts.None;
            foreach (var face in faces)
            {
                Assert.That(seen & face, Is.EqualTo(BoxContacts.None), face.ToString());
                seen |= face;
            }

            Assert.That(seen, Is.EqualTo(BoxContacts.Above | BoxContacts.Below | BoxContacts.Sides));
        }
    }
}

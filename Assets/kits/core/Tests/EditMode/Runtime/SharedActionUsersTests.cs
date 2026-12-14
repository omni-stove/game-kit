using NUnit.Framework;
using UnityEngine.InputSystem;

namespace GameKit.Runtime.Tests
{
    public sealed class SharedActionUsersTests
    {
        private InputAction _interact;

        [SetUp]
        public void SetUp()
        {
            SharedActionUsers.ResetForPlay();
            _interact = new InputAction("Interact", InputActionType.Button, "<Keyboard>/e");
        }

        [TearDown]
        public void TearDown()
        {
            _interact.Dispose();
            SharedActionUsers.ResetForPlay();
        }

        [Test]
        public void TheActionStaysEnabledUntilTheLastUserReleasesIt()
        {
            SharedActionUsers.Acquire(_interact);
            SharedActionUsers.Acquire(_interact);
            Assert.That(_interact.enabled, Is.True);
            Assert.That(SharedActionUsers.CountUsers(_interact), Is.EqualTo(2));

            Assert.That(SharedActionUsers.Release(_interact), Is.True);
            Assert.That(_interact.enabled, Is.True, "the first user to enable it leaving must not stop the other");
            Assert.That(SharedActionUsers.CountUsers(_interact), Is.EqualTo(1));

            Assert.That(SharedActionUsers.Release(_interact), Is.True);
            Assert.That(_interact.enabled, Is.False);
            Assert.That(SharedActionUsers.CountUsers(_interact), Is.EqualTo(0));
        }

        [Test]
        public void AnActionEnabledElsewhereIsLeftEnabled()
        {
            _interact.Enable();

            SharedActionUsers.Acquire(_interact);
            SharedActionUsers.Release(_interact);

            Assert.That(_interact.enabled, Is.True);
        }

        [Test]
        public void AnActionDisabledElsewhereWhileInUseIsEnabledAgainAndReturnedByTheLastUser()
        {
            _interact.Enable();
            SharedActionUsers.Acquire(_interact);
            _interact.Disable();

            SharedActionUsers.Acquire(_interact);
            Assert.That(_interact.enabled, Is.True);

            SharedActionUsers.Release(_interact);
            Assert.That(_interact.enabled, Is.True);
            SharedActionUsers.Release(_interact);
            Assert.That(_interact.enabled, Is.False);
        }

        [Test]
        public void ReleasingWithoutAcquiringChangesNothing()
        {
            _interact.Enable();

            Assert.That(SharedActionUsers.Release(_interact), Is.False);
            Assert.That(SharedActionUsers.Release(null), Is.False);
            Assert.That(_interact.enabled, Is.True);
            Assert.That(SharedActionUsers.CountUsers(null), Is.EqualTo(0));
        }

        [Test]
        public void AcquiringNothingIsRejected()
        {
            Assert.That(() => SharedActionUsers.Acquire(null), Throws.ArgumentNullException);
        }
    }
}

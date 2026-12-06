using Action3D.Runtime;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Action3D.Tests
{
    public sealed class HumanFigureTests
    {
        private GameObject _body;

        [TearDown]
        public void TearDown()
        {
            if (_body != null)
            {
                Object.DestroyImmediate(_body);
            }
        }

        [Test]
        public void NothingIsAttachedToAModelWithoutAnAnimator()
        {
            _body = new GameObject("Model");

            Assert.That(HumanFigure.AttachIfHuman(_body), Is.Null);
            Assert.That(_body.GetComponent<HumanFigure>(), Is.Null);
            Assert.That(HumanFigure.AttachIfHuman(null), Is.Null);
        }

        [Test]
        public void NothingIsAttachedToAModelWhoseAnimatorIsNotHumanoid()
        {
            _body = new GameObject("Model");
            new GameObject("Rig").AddComponent<Animator>().transform.SetParent(_body.transform, false);

            Assert.That(HumanFigure.AttachIfHuman(_body), Is.Null);
            Assert.That(_body.GetComponent<HumanFigure>(), Is.Null);
        }
    }
}

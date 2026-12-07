using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace GameKit.Runtime.Tests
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

        [Test]
        public void TheAnimatorValuesKeepTheNamesTheAction3DModelsWereMadeFor()
        {
            Assert.That(HumanFigure.SpeedParameter, Is.EqualTo("Speed"));
            Assert.That(HumanFigure.StrideRateParameter, Is.EqualTo("StrideRate"));
            Assert.That(HumanFigure.GroundedParameter, Is.EqualTo("Grounded"));
            Assert.That(HumanFigure.DefaultSharpness, Is.EqualTo(12f));
            Assert.That(HumanFigure.DefaultHipShare, Is.EqualTo(0.6f));
        }

        [Test]
        public void AFigureWithoutAnAnimatorStaysStillAndTakesAnyMotion()
        {
            _body = new GameObject("Model");
            var figure = _body.AddComponent<HumanFigure>();

            Assert.DoesNotThrow(() => figure.Drive(new Vector3(float.NaN, 0f, float.PositiveInfinity), true));
            Assert.DoesNotThrow(() => figure.Drive(new Vector3(3f, 0f, 1f), false));
            Assert.That(figure.Animator, Is.Null);
            Assert.That(figure.LegDegrees, Is.EqualTo(0f));
            Assert.That(figure.Lift, Is.EqualTo(0f));
        }
    }
}

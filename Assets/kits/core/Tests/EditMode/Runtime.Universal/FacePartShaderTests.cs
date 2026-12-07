using NUnit.Framework;
using UnityEngine;

namespace GameKit.Runtime.Universal.Tests
{
    public sealed class FacePartShaderTests
    {
        [Test]
        public void TheShaderReadsWhatTheRigWrites()
        {
            var shader = Shader.Find(FacePartsRig.ShaderName);

            Assert.That(shader, Is.Not.Null);
            Assert.That(shader.FindPropertyIndex(FacePartsRig.ParamsProperty), Is.GreaterThanOrEqualTo(0));
            Assert.That(shader.FindPropertyIndex("_BaseMap"), Is.GreaterThanOrEqualTo(0));
            Assert.That(shader.FindPropertyIndex("_CellGrid"), Is.GreaterThanOrEqualTo(0));
        }
    }
}

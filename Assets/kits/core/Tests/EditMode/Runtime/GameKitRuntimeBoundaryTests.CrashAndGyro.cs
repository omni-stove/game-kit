using System;
using System.Linq;
using NUnit.Framework;

namespace GameKit.Runtime.Tests
{
    public sealed partial class GameKitRuntimeBoundaryTests
    {
        internal static readonly Type[] CrashAndGyroTypes =
        {
            typeof(CrashCapture),
            typeof(GyroLook),
            typeof(GyroLookLog),
        };

        [Test]
        public void CrashCaptureAndGyroLookTakeNoShooterType()
        {
            foreach (var type in CrashAndGyroTypes)
            {
                var signatures = type.GetConstructors().SelectMany(c => c.GetParameters()).Select(p => p.ParameterType)
                    .Concat(type.GetMethods().SelectMany(m => m.GetParameters().Select(p => p.ParameterType).Append(m.ReturnType)))
                    .Concat(type.GetProperties().Select(p => p.PropertyType));

                Assert.That(signatures.Select(t => t.Namespace ?? string.Empty), Has.None.StartsWith("Shooter"), type.Name);
            }
        }

        [Test]
        public void GyroLookKeepsTheLogTagOfTheShooterKit()
        {
            Assert.That(GyroLookLog.LogTag, Is.EqualTo("[Gyro]"));
        }
    }
}

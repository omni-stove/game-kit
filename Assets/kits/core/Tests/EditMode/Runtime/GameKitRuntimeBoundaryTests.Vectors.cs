using System;
using NUnit.Framework;

namespace GameKit.Runtime.Tests
{
    public sealed partial class GameKitRuntimeBoundaryTests
    {
        internal static readonly Type[] VectorTypes =
        {
            typeof(VectorConversions),
        };

        [Test]
        public void TheVectorConversionsAreExtensionMethods()
        {
            Assert.That(typeof(VectorConversions).IsAbstract && typeof(VectorConversions).IsSealed, Is.True);
            foreach (var method in typeof(VectorConversions).GetMethods(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static))
            {
                Assert.That(method.IsDefined(typeof(System.Runtime.CompilerServices.ExtensionAttribute), false), Is.True, method.Name);
            }
        }
    }
}

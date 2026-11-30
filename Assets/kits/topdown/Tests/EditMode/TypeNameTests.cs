using System;
using System.Linq;
using NUnit.Framework;
using TopDown.Core;
using TopDown.Editor;
using TopDown.Runtime;

namespace TopDown.Tests
{
    public sealed class TypeNameTests
    {
        [Test]
        public void NoTypeRepeatsTheKitNameOfItsNamespace()
        {
            var assemblies = new[] { typeof(Game).Assembly, typeof(Bootstrap).Assembly, typeof(SceneBuilder).Assembly, typeof(TypeNameTests).Assembly };

            var repeated = assemblies
                .SelectMany(assembly => assembly.GetTypes())
                .Where(type => type.Name.StartsWith("TopDown", StringComparison.Ordinal) || type.Name.StartsWith("ITopDown", StringComparison.Ordinal))
                .Select(type => type.FullName)
                .ToArray();

            Assert.That(repeated, Is.Empty);
        }
    }
}

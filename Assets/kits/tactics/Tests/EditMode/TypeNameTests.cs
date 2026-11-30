using System;
using System.Linq;
using NUnit.Framework;
using Tactics.Core;
using Tactics.Editor;
using Tactics.Runtime;

namespace Tactics.Tests
{
    public sealed class TypeNameTests
    {
        [Test]
        public void NoTypeRepeatsTheKitNameOfItsNamespace()
        {
            var assemblies = new[] { typeof(Game).Assembly, typeof(Bootstrap).Assembly, typeof(SceneBuilder).Assembly, typeof(TypeNameTests).Assembly };

            var repeated = assemblies
                .SelectMany(assembly => assembly.GetTypes())
                .Where(type => type.Name.StartsWith("Tactics", StringComparison.Ordinal) || type.Name.StartsWith("ITactics", StringComparison.Ordinal))
                .Select(type => type.FullName)
                .ToArray();

            Assert.That(repeated, Is.Empty);
        }
    }
}

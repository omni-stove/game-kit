using System;
using System.Linq;
using NUnit.Framework;
using Shmup.Core;
using Shmup.Runtime;

namespace Shmup.Tests
{
    public sealed class TypeNameTests
    {
        [Test]
        public void NoTypeRepeatsTheKitNameOfItsNamespace()
        {
            var assemblies = new[] { typeof(Game).Assembly, typeof(Bootstrap).Assembly, typeof(TypeNameTests).Assembly };

            var repeated = assemblies
                .SelectMany(assembly => assembly.GetTypes())
                .Where(type => type.Name.StartsWith("Shmup", StringComparison.Ordinal) || type.Name.StartsWith("IShmup", StringComparison.Ordinal))
                .Select(type => type.FullName)
                .ToArray();

            Assert.That(repeated, Is.Empty);
        }
    }
}

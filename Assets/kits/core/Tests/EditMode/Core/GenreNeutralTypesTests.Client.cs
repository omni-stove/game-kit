using System;
using System.Linq;
using System.Reflection;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    public sealed partial class GenreNeutralTypesTests
    {
        internal static readonly Type[] ClientTypes =
        {
            typeof(ClientPlatform),
            typeof(ClientBuildOptions),
        };

        [Test]
        public void ClientBuildTakesTheExecutableNameFromTheGame()
        {
            var constants = typeof(ClientBuildOptions)
                .GetFields(BindingFlags.Public | BindingFlags.Static)
                .Where(field => field.IsLiteral)
                .Select(field => field.Name);

            Assert.That(constants, Has.No.Member("ExecutableName"));
            Assert.That(typeof(ClientBuildOptions).GetConstructor(new[] { typeof(ClientPlatform), typeof(string) }), Is.Not.Null);
            Assert.That(typeof(ClientBuildOptions).GetConstructor(new[] { typeof(ClientPlatform) }), Is.Null);
        }
    }
}

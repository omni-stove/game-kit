using System.Linq;
using System.Reflection;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    public sealed partial class GameKitBoundaryTests
    {
        internal static readonly KitArea DamageNumbersArea = new KitArea(
            "GameKit.Core",
            new[]
            {
                typeof(DamageNumberSettings),
                typeof(DamageNumber),
                typeof(DamageNumberFeed),
            },
            new[]
            {
                typeof(DamageNumberFeed),
            });

        [Test]
        public void ADamageNumberCarriesNoHitZone()
        {
            var names = typeof(DamageNumber).GetProperties(BindingFlags.Public | BindingFlags.Instance).Select(p => p.Name).ToArray();

            Assert.That(names, Is.EquivalentTo(_expectedDamageNumberProperties));
        }

        private static readonly string[] _expectedDamageNumberProperties = { "Id", "Damage", "Critical", "Killed", "Point", "AgeSeconds" };

        [Test]
        public void TheFeedTakesPlainHitValues()
        {
            var add = typeof(DamageNumberFeed).GetMethod("Add", BindingFlags.Public | BindingFlags.Instance);

            Assert.That(add, Is.Not.Null);
            Assert.That(
                add.GetParameters().Select(p => p.ParameterType.Namespace),
                Has.All.StartsWith("System"));
        }
    }
}

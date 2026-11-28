using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    public sealed partial class GenreNeutralTypesTests
    {
        [TestCaseSource(nameof(MovedFromShooterCases))]
        public void GenreNeutralTypeLivesInTheGameKitCore(Type type)
        {
            Assert.That(type.Assembly.GetName().Name, Is.EqualTo("GameKit.Core"), type.Name);
            Assert.That(type.Namespace, Is.EqualTo("GameKit.Core"), type.Name);
            Assert.That(type.IsPublic, Is.True, type.Name);
        }

        [Test]
        public void AreaFilesListEachMovedTypeOnce()
        {
            var types = MovedFromShooter().ToArray();

            Assert.That(types, Is.Not.Empty);
            Assert.That(types, Is.Unique);
        }

        [TestCase(typeof(PingAim), "IsFinite")]
        [TestCase(typeof(MinimapContact), "RequireFinite")]
        [TestCase(typeof(MinimapContact), "NormalizeHeading")]
        [TestCase(typeof(MinimapContact), "DescribePose")]
        public void MarkerHelperIsPublicForGenreKits(Type type, string method)
        {
            var found = type.GetMethod(method, BindingFlags.Public | BindingFlags.Static);

            Assert.That(found, Is.Not.Null);
        }

        private static IEnumerable<TestCaseData> MovedFromShooterCases()
        {
            return MovedFromShooter().Select(type => new TestCaseData(type));
        }

        // 分野ごとの partial のファイルが Type[] の static フィールドを足すだけで済むよう、ここに一覧を書かずリフレクションで集める。
        // フィールドはリフレクションでしか読まないので、private だと未使用の警告になる。internal にして NonPublic で拾う。
        private static IEnumerable<Type> MovedFromShooter()
        {
            return typeof(GenreNeutralTypesTests)
                .GetFields(BindingFlags.NonPublic | BindingFlags.Static)
                .Where(field => field.FieldType == typeof(Type[]))
                .OrderBy(field => field.Name, StringComparer.Ordinal)
                .SelectMany(field => (Type[])field.GetValue(null));
        }
    }
}

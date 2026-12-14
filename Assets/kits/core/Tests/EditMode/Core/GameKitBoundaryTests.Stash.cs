using System;
using System.Linq;
using System.Reflection;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    public sealed partial class GameKitBoundaryTests
    {
        internal static readonly KitArea StashArea = new KitArea(
            "GameKit.Core",
            new[]
            {
                typeof(Stash),
                typeof(StashStatus),
            },
            new[]
            {
                typeof(Stash),
                typeof(StashStatus),
            });

        [TestCase(typeof(Stash))]
        [TestCase(typeof(StashStatus))]
        public void StashLivesInTheCoreAssembly(Type type)
        {
            Assert.That(type.Assembly, Is.SameAs(typeof(StashSpec).Assembly), type.Name);
        }

        [TestCase(typeof(Stash))]
        [TestCase(typeof(StashStatus))]
        public void StashTakesNoGenreType(Type type)
        {
            const BindingFlags members = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;
            var used = type.GetConstructors(members).SelectMany(c => c.GetParameters()).Select(p => p.ParameterType)
                .Concat(type.GetMethods(members).SelectMany(m => m.GetParameters().Select(p => p.ParameterType).Append(m.ReturnType)))
                .Concat(type.GetProperties(members).Select(p => p.PropertyType))
                .Concat(type.GetFields(members).Select(f => f.FieldType))
                .Concat(type.GetEvents(members).Select(e => e.EventHandlerType))
                .SelectMany(Unwrap)
                .Select(t => t.Namespace ?? string.Empty)
                .Distinct()
                .ToArray();

            Assert.That(used, Has.None.StartsWith("Shooter"), type.Name);
        }

        // List<StashEntry> や配列の中身まで見ないと、引数の型だけ見てもジャンルの型が紛れ込んだことに気付けない。
        private static Type[] Unwrap(Type type)
        {
            if (type.HasElementType)
            {
                return Unwrap(type.GetElementType()).Append(type).ToArray();
            }

            if (type.IsGenericType)
            {
                return type.GetGenericArguments().SelectMany(Unwrap).Append(type).ToArray();
            }

            return new[] { type };
        }
    }
}

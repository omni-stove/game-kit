using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

namespace GameKit.Runtime.Tests
{
    public sealed partial class GameKitRuntimeBoundaryTests
    {
        private const BindingFlags _declaredMembers =
            BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;

        internal static readonly Type[] CoverSoundTypes =
        {
            typeof(CoverPoint),
            typeof(CoverPointRegistry),
            typeof(SoundStimuli),
        };

        [TestCaseSource(nameof(CoverSoundTypeCases))]
        public void CoverAndSoundComponentsUseNoGenreType(Type type)
        {
            var foreign = TypesUsedBy(type)
                .Where(used => !IsSystemKitOrEngineType(used))
                .Select(used => used.FullName)
                .Distinct()
                .ToArray();

            Assert.That(foreign, Is.Empty, type.Name);
        }

        [Test]
        public void TheGenreTypeCheckSeesTheRegistrysPrivateFieldsAndTheEvent()
        {
            var registry = TypesUsedBy(typeof(CoverPointRegistry)).ToArray();
            var stimuli = TypesUsedBy(typeof(SoundStimuli)).ToArray();

            Assert.That(registry, Has.Member(typeof(GameKit.Core.CoverPointSelector)), "the private selector");
            Assert.That(registry, Has.Member(typeof(CoverPoint)), "the private marker list");
            Assert.That(stimuli, Has.Member(typeof(GameKit.Core.SoundStimulus)), "the event's handler type");
        }

        [Test]
        public void CoverPointsAreComponentsAGameCanPlaceItself()
        {
            Assert.That(typeof(MonoBehaviour).IsAssignableFrom(typeof(CoverPoint)), Is.True);
            Assert.That(typeof(MonoBehaviour).IsAssignableFrom(typeof(CoverPointRegistry)), Is.True);
            Assert.That(CoverPointRegistry.LogTag, Is.EqualTo("[Cover]"));
            Assert.That(CoverPointRegistry.NavMeshSnapRadius, Is.EqualTo(1f));
        }

        private static IEnumerable<TestCaseData> CoverSoundTypeCases()
        {
            return CoverSoundTypes.Select(type => new TestCaseData(type));
        }

        private static IEnumerable<Type> TypesUsedBy(Type type)
        {
            var used = new List<Type>();
            if (type.BaseType != null)
            {
                used.AddRange(Unwrap(type.BaseType));
            }

            used.AddRange(type.GetInterfaces().SelectMany(Unwrap));
            used.AddRange(type.GetFields(_declaredMembers).SelectMany(field => Unwrap(field.FieldType)));
            used.AddRange(type.GetProperties(_declaredMembers).SelectMany(property => Unwrap(property.PropertyType)));
            used.AddRange(type.GetEvents(_declaredMembers).SelectMany(e => Unwrap(e.EventHandlerType)));
            foreach (var method in type.GetMethods(_declaredMembers))
            {
                used.AddRange(Unwrap(method.ReturnType));
                used.AddRange(method.GetParameters().SelectMany(parameter => Unwrap(parameter.ParameterType)));
            }

            foreach (var constructor in type.GetConstructors(_declaredMembers))
            {
                used.AddRange(constructor.GetParameters().SelectMany(parameter => Unwrap(parameter.ParameterType)));
            }

            foreach (var nested in type.GetNestedTypes(_declaredMembers))
            {
                used.AddRange(TypesUsedBy(nested));
            }

            return used;
        }

        private static IEnumerable<Type> Unwrap(Type type)
        {
            if (type.HasElementType)
            {
                return Unwrap(type.GetElementType());
            }

            if (type.IsGenericParameter)
            {
                return Array.Empty<Type>();
            }

            if (type.IsGenericType)
            {
                return new[] { type.GetGenericTypeDefinition() }.Concat(type.GetGenericArguments().SelectMany(Unwrap));
            }

            return new[] { type };
        }

        private static bool IsSystemKitOrEngineType(Type type)
        {
            var space = type.Namespace ?? string.Empty;
            return IsUnder(space, "System") || IsUnder(space, "GameKit") || IsUnder(space, "UnityEngine");
        }

        private static bool IsUnder(string space, string root)
        {
            return space == root || space.StartsWith(root + ".", StringComparison.Ordinal);
        }
    }
}

using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using GameKit.World;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    public sealed partial class GameKitBoundaryTests
    {
        private const BindingFlags _declared =
            BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;

        private static readonly Type[] _killCamAssistLadderTypes =
        {
            typeof(KillCamBuffer),
            typeof(KillCamClip),
            typeof(KillCamPose),
            typeof(KillCamPlayback),
            typeof(KillCamStatus),
            typeof(DamageLedger),
            typeof(AssistSpec),
            typeof(AssistJson),
            typeof(LadderClimb),
            typeof(LadderSpan),
        };

        [TestCaseSource(nameof(KillCamAssistLadderTypes))]
        public void KillCamAssistAndLadderTypesUseNoGenreType(Type type)
        {
            var foreign = MemberTypesOf(type)
                .Where(used => !IsSystemOrKitType(used))
                .Select(used => used.FullName)
                .Distinct()
                .ToArray();

            Assert.That(foreign, Is.Empty, type.Name);
        }

        [Test]
        public void TheGenreTypeCheckSeesPrivateFieldsAndNestedTypes()
        {
            var used = MemberTypesOf(typeof(DamageLedger)).ToArray();

            Assert.That(used, Has.Member(typeof(AssistSpec)));
            Assert.That(used, Has.Member(typeof(Dictionary<,>)), "the private ledger field");
            Assert.That(used, Has.Member(typeof(long)), "a field of the nested total");
        }

        private static IEnumerable<TestCaseData> KillCamAssistLadderTypes()
        {
            return _killCamAssistLadderTypes.Select(type => new TestCaseData(type));
        }

        private static IEnumerable<Type> MemberTypesOf(Type type)
        {
            if (type.BaseType != null)
            {
                foreach (var used in UnwrapUsed(type.BaseType))
                {
                    yield return used;
                }
            }

            foreach (var used in type.GetInterfaces().SelectMany(UnwrapUsed))
            {
                yield return used;
            }

            foreach (var field in type.GetFields(_declared))
            {
                foreach (var used in UnwrapUsed(field.FieldType))
                {
                    yield return used;
                }
            }

            foreach (var property in type.GetProperties(_declared))
            {
                foreach (var used in UnwrapUsed(property.PropertyType))
                {
                    yield return used;
                }
            }

            foreach (var method in type.GetMethods(_declared))
            {
                foreach (var used in UnwrapUsed(method.ReturnType).Concat(method.GetParameters().SelectMany(p => UnwrapUsed(p.ParameterType))))
                {
                    yield return used;
                }
            }

            foreach (var constructor in type.GetConstructors(_declared))
            {
                foreach (var used in constructor.GetParameters().SelectMany(p => UnwrapUsed(p.ParameterType)))
                {
                    yield return used;
                }
            }

            foreach (var nested in type.GetNestedTypes(_declared))
            {
                foreach (var used in MemberTypesOf(nested))
                {
                    yield return used;
                }
            }
        }

        private static IEnumerable<Type> UnwrapUsed(Type type)
        {
            if (type.HasElementType)
            {
                foreach (var used in UnwrapUsed(type.GetElementType()))
                {
                    yield return used;
                }

                yield break;
            }

            if (type.IsGenericParameter)
            {
                yield break;
            }

            if (type.IsGenericType)
            {
                yield return type.GetGenericTypeDefinition();
                foreach (var used in type.GetGenericArguments().SelectMany(UnwrapUsed))
                {
                    yield return used;
                }

                yield break;
            }

            yield return type;
        }

        private static bool IsSystemOrKitType(Type type)
        {
            var space = type.Namespace ?? string.Empty;
            return space == "System" || space.StartsWith("System.", StringComparison.Ordinal)
                || space == "GameKit" || space.StartsWith("GameKit.", StringComparison.Ordinal);
        }
    }
}

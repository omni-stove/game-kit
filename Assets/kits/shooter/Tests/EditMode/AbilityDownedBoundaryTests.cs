using System;
using System.Linq;
using GameKit.Core;
using NUnit.Framework;
using Shooter.Core;

namespace Shooter.Tests.EditMode
{
    public sealed class AbilityDownedBoundaryTests
    {
        private static readonly Type[] _movedTypes =
        {
            typeof(AbilityPhase),
            typeof(AbilitySlot),
            typeof(AbilitySlotStep),
            typeof(AbilitySpec),
            typeof(AbilityUseBlock),
            typeof(AbilitySelection),
            typeof(DownedTracker),
            typeof(ReviveStep),
            typeof(ReviveRejection),
            typeof(ReviveHoldTable),
            typeof(ReviveHold),
        };

        [Test]
        public void MovedTypes_LiveInTheGameKitCore()
        {
            foreach (var type in _movedTypes)
            {
                Assert.That(type.Assembly.GetName().Name, Is.EqualTo("GameKit.Core"), type.Name);
                Assert.That(type.Namespace, Is.EqualTo("GameKit.Core"), type.Name);
            }
        }

        // 移した型と同じ名前の型がシューターに残ると、両方の using を持つファイルで名前がぶつかる
        [Test]
        public void NoShooterAssemblyKeepsAMovedTypeName()
        {
            var shooterAssemblies = AppDomain.CurrentDomain.GetAssemblies()
                .Where(a => a.GetName().Name.StartsWith("Shooter.", StringComparison.Ordinal))
                .ToArray();

            Assert.That(shooterAssemblies, Is.Not.Empty);
            foreach (var assembly in shooterAssemblies)
            {
                foreach (var type in _movedTypes)
                {
                    Assert.That(assembly.GetType("Shooter.Core." + type.Name, false), Is.Null, assembly.GetName().Name + " " + type.Name);
                }
            }
        }

        [Test]
        public void ShooterRuleSwitchesAndReviveReachStayInTheShooterCore()
        {
            Assert.That(typeof(Abilities).Assembly.GetName().Name, Is.EqualTo("Shooter.Core"));
            Assert.That(typeof(Downed).Assembly.GetName().Name, Is.EqualTo("Shooter.Core"));
            Assert.That(typeof(ReviveReach).Assembly.GetName().Name, Is.EqualTo("Shooter.Core"));
            Assert.That(typeof(ReviveReach).GetMethod(nameof(ReviveReach.Check)).ReturnType, Is.EqualTo(typeof(ReviveRejection)));
        }
    }
}

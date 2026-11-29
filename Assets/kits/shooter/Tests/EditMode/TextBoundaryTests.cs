using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using GameKit.Core;
using NUnit.Framework;

namespace Shooter.Tests.EditMode
{
    // ゲームの流れのアセンブリの多くはこのテストのアセンブリから参照していないので、読み込み済みのアセンブリを名前で探す
    public sealed class TextBoundaryTests
    {
        private const string CoreAssembly = "GameKit.Core";

        private const BindingFlags Declared =
            BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;

        private static readonly Type[] _textTypes =
        {
            typeof(StringTable),
            typeof(ITextSource),
            typeof(LocalizedText),
            typeof(TextLookup),
        };

        private static readonly string[] _gameFlowAssemblies =
        {
            "Shooter.Core",
            "Shooter.Core.BattleRoyale",
            "Shooter.Core.CoopHold",
            "Shooter.Core.Extraction",
            "Shooter.Core.Grapple",
            "Shooter.Core.Presentation",
            "Shooter.Core.Vehicle",
            "Shooter.Runtime",
            "Shooter.Interaction",
            "Shooter.Services",
            "Shooter.Telemetry",
            "Shooter.Vision",
            "Shooter.Protocol",
            "Shooter.NetV2",
            "Shooter.NetV2.Client",
            "Shooter.Progression",
            "Shooter.Campaign.Core",
            "Shooter.Campaign",
            "Shooter.Aircraft.Core",
            "Shooter.Aircraft",
            "Shooter.Stealth.Core",
            "Shooter.Stealth",
        };

        [Test]
        public void TextTypes_LiveInTheGameKitCoreAssembly()
        {
            foreach (var type in _textTypes)
            {
                Assert.That(type.Assembly.GetName().Name, Is.EqualTo(CoreAssembly), type.Name);
                Assert.That(type.Namespace, Is.EqualTo("GameKit.Core"), type.Name);
            }

            Assert.That(typeof(StringTable).GetInterfaces(), Does.Contain(typeof(ITextSource)));
        }

        [TestCaseSource(nameof(_gameFlowAssemblies))]
        public void GameFlowAssembly_UsesNoTextTableInItsTypes(string assemblyName)
        {
            var assembly = Loaded(assemblyName);

            Assert.That(assembly, Is.Not.Null, assemblyName + " is not loaded");
            Assert.That(UsesOfTextTypes(TypesOf(assembly)), Is.Empty, assemblyName);
        }

        [Test]
        public void GameFlowAssemblies_DoNotIncludeTheDemoUi()
        {
            Assert.That(_gameFlowAssemblies, Has.None.EqualTo("Shooter.Runtime.UI"));
            Assert.That(_gameFlowAssemblies, Is.Unique);
        }

        [Test]
        public void TheCheck_FindsTextTypesInFieldsArgumentsReturnsAndGenerics()
        {
            var uses = UsesOfTextTypes(new[] { typeof(UsesText), typeof(TextSourceImpl) });

            Assert.That(uses, Has.Some.Contain("UsesText field _table"));
            Assert.That(uses, Has.Some.Contain("UsesText field _later"));
            Assert.That(uses, Has.Some.Contain("UsesText field _lines"));
            Assert.That(uses, Has.Some.Contain("UsesText method Show argument text"));
            Assert.That(uses, Has.Some.Contain("UsesText method Source returns"));
            Assert.That(uses, Has.Some.Contain("UsesText constructor argument source"));
            Assert.That(uses, Has.Some.Contain("TextSourceImpl implements"));
        }

        [Test]
        public void TheCheck_PassesTypesThatCarryOnlyKeys()
        {
            Assert.That(UsesOfTextTypes(new[] { typeof(KeysOnly) }), Is.Empty);
        }

        private static Assembly Loaded(string name)
        {
            return AppDomain.CurrentDomain.GetAssemblies().FirstOrDefault(a => a.GetName().Name == name);
        }

        private static IEnumerable<Type> TypesOf(Assembly assembly)
        {
            try
            {
                return assembly.GetTypes();
            }
            catch (ReflectionTypeLoadException e)
            {
                return e.Types.Where(t => t != null);
            }
        }

        private static List<string> UsesOfTextTypes(IEnumerable<Type> types)
        {
            var uses = new List<string>();
            foreach (var type in types)
            {
                var owner = type.FullName ?? type.Name;
                if (type.BaseType != null && Mentions(type.BaseType))
                {
                    uses.Add($"{owner} extends {type.BaseType}");
                }

                foreach (var implemented in type.GetInterfaces().Where(Mentions))
                {
                    uses.Add($"{owner} implements {implemented}");
                }

                foreach (var field in type.GetFields(Declared).Where(f => Mentions(f.FieldType)))
                {
                    uses.Add($"{owner} field {field.Name}: {field.FieldType}");
                }

                foreach (var constructor in type.GetConstructors(Declared))
                {
                    AddArguments(uses, owner + " constructor", constructor);
                }

                foreach (var method in type.GetMethods(Declared))
                {
                    AddArguments(uses, owner + " method " + method.Name, method);
                    if (Mentions(method.ReturnType))
                    {
                        uses.Add($"{owner} method {method.Name} returns {method.ReturnType}");
                    }
                }
            }

            return uses;
        }

        private static void AddArguments(List<string> uses, string where, MethodBase method)
        {
            foreach (var parameter in method.GetParameters().Where(p => Mentions(p.ParameterType)))
            {
                uses.Add($"{where} argument {parameter.Name}: {parameter.ParameterType}");
            }
        }

        // Func<StringTable> や LocalizedText[] のように包んで持つ形も、表の型を参照しているものとして数える
        private static bool Mentions(Type type)
        {
            if (_textTypes.Contains(type))
            {
                return true;
            }

            if (type.HasElementType)
            {
                return Mentions(type.GetElementType());
            }

            return type.IsGenericType && !type.IsGenericTypeDefinition && type.GetGenericArguments().Any(Mentions);
        }

        private sealed class UsesText
        {
            private readonly StringTable _table;
            private readonly Func<ITextSource> _later;
            private readonly List<LocalizedText[]> _lines = new List<LocalizedText[]>();

            public UsesText(ITextSource source)
            {
                _later = () => source;
                _table = null;
            }

            public int LineCount => _lines.Count + (_table == null ? 0 : 1);

            public static string Show(LocalizedText text)
            {
                return text.Key;
            }

            public ITextSource Source()
            {
                return _later();
            }
        }

        private sealed class TextSourceImpl : ITextSource
        {
            public bool Contains(string key)
            {
                return false;
            }

            public string Get(string key)
            {
                return key;
            }

            public string Format(string key, params object[] args)
            {
                return key;
            }

            public string FormatPlural(string key, PluralOperands count, params object[] args)
            {
                return key;
            }

            public string Resolve(LocalizedText text)
            {
                return text.Key;
            }
        }

        private sealed class KeysOnly
        {
            private readonly Dictionary<string, object[]> _args = new Dictionary<string, object[]>();

            public string Key { get; } = "hud.reloading";

            public int Count => _args.Count;

            public void Add(string key, params object[] args)
            {
                _args[key] = args;
            }
        }
    }
}

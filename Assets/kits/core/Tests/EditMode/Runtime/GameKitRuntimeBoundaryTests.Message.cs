using System;
using System.Linq;
using System.Reflection;
using NUnit.Framework;

namespace GameKit.Runtime.Tests
{
    public sealed partial class GameKitRuntimeBoundaryTests
    {
        internal static readonly Type[] MessageTypes =
        {
            typeof(MessageWindow),
            typeof(MessageWindowView),
            typeof(StandInMessageWindowView),
            typeof(StorySaveSlotFiles),
            typeof(StorySaveSlotActions),
            typeof(StorySaveKeys),
            typeof(ChoiceView),
            typeof(StandInChoiceView),
            typeof(StoryChoicePresenter),
            typeof(BacklogView),
            typeof(StandInBacklogView),
            typeof(BacklogLine),
            typeof(ListMenuView),
            typeof(StandInListMenuView),
            typeof(StandInListDrawer),
            typeof(StandInRubyDrawer),
            typeof(ListMenuState),
            typeof(ListMenuRow),
        };

        [Test]
        public void TheMessageWindowHoldsNoUiType()
        {
            var fields = typeof(MessageWindow).GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            var namespaces = fields.Select(field => field.FieldType.Namespace ?? string.Empty).ToArray();

            Assert.That(namespaces, Has.None.StartsWith("UnityEngine.UI"));
            Assert.That(namespaces, Has.None.StartsWith("UnityEngine.UIElements"));
            Assert.That(namespaces, Has.None.StartsWith("TMPro"));
        }

        [Test]
        public void TheMessageWindowLogsUnderTheMessageTag()
        {
            Assert.That(MessageWindow.LogTag, Is.EqualTo("[Message]"));
        }
    }
}

using System;
using System.Collections.Generic;

namespace GameKit.Core
{
    public sealed class DialogueSpec
    {
        // 会話はゲームの物語で決まり、キットに既定の物語は無いので、空を既定にする。
        public static IReadOnlyList<DialogueDefinition> DefaultDialogues { get; } = Array.Empty<DialogueDefinition>();

        // 端で反対の端へ回るのは、選択肢が少ない ADV の会話で上下どちらからでも届くようにするため。
        public const bool DefaultWrapSelection = true;

        public static DialogueSpec Default { get; } = new DialogueSpec();

        public DialogueSpec(IReadOnlyList<DialogueDefinition> dialogues = null, bool wrapSelection = DefaultWrapSelection)
        {
            Dialogues = dialogues == null ? DefaultDialogues : Array.AsReadOnly(SpecLists.UniqueById(dialogues, d => d.Id, nameof(dialogues)));
            WrapSelection = wrapSelection;
        }

        public IReadOnlyList<DialogueDefinition> Dialogues { get; }

        public bool WrapSelection { get; }

        public DialogueDefinition Find(string id)
        {
            return SpecLists.FindById(Dialogues, d => d.Id, id);
        }
    }

    public sealed class DialogueDefinition
    {
        // start を書かなければ最初の節から始める。
        public DialogueDefinition(string id, IReadOnlyList<DialogueNode> nodes, string start = null)
        {
            Id = SpecLists.Id(id, nameof(id));
            if (nodes == null)
            {
                throw new ArgumentNullException(nameof(nodes));
            }

            var copy = SpecLists.UniqueById(nodes, n => n.Id, nameof(nodes));
            if (copy.Length == 0)
            {
                throw new ArgumentException("dialogue '" + Id + "' must have at least one node", nameof(nodes));
            }

            Nodes = Array.AsReadOnly(copy);
            Start = start == null ? copy[0].Id : SpecLists.Id(start, nameof(start));
            if (FindNode(Start) == null)
            {
                throw new ArgumentException("dialogue '" + Id + "' starts at the unknown node '" + Start + "'", nameof(start));
            }

            foreach (var node in copy)
            {
                CheckNext(node.Next, "node '" + node.Id + "'", nameof(nodes));
                foreach (var choice in node.Choices)
                {
                    CheckNext(choice.Next, "a choice of node '" + node.Id + "'", nameof(nodes));
                }
            }
        }

        public string Id { get; }

        public IReadOnlyList<DialogueNode> Nodes { get; }

        public string Start { get; }

        public DialogueNode FindNode(string id)
        {
            return SpecLists.FindById(Nodes, n => n.Id, id);
        }

        private void CheckNext(string next, string what, string paramName)
        {
            if (next.Length > 0 && FindNode(next) == null)
            {
                throw new ArgumentException("dialogue '" + Id + "': " + what + " goes to the unknown node '" + next + "'", paramName);
            }
        }
    }

    public sealed class DialogueNode
    {
        public DialogueNode(string id, string lineKey, string speakerKey = null, string next = null, IReadOnlyList<DialogueChoice> choices = null)
        {
            Id = SpecLists.Id(id, nameof(id));
            LineKey = SpecLists.Id(lineKey, nameof(lineKey));
            SpeakerKey = SpecGuard.NameKey(speakerKey);
            Next = SpecGuard.ReferenceId(next);
            Choices = choices == null ? Array.Empty<DialogueChoice>() : (IReadOnlyList<DialogueChoice>)Array.AsReadOnly(CopyChoices(choices));
        }

        public string Id { get; }

        // 文言は言語ごとにゲームが引くので、キーだけを持つ。
        public string LineKey { get; }

        // 空なら地の文
        public string SpeakerKey { get; }

        // 空なら会話を終える。選べる選択肢があるときは使わず、どれも出ないときだけここへ進む。
        public string Next { get; }

        public IReadOnlyList<DialogueChoice> Choices { get; }

        private static DialogueChoice[] CopyChoices(IReadOnlyList<DialogueChoice> choices)
        {
            var copy = new DialogueChoice[choices.Count];
            for (var i = 0; i < copy.Length; i++)
            {
                copy[i] = choices[i] ?? throw new ArgumentException("choices must not contain null", nameof(choices));
            }

            return copy;
        }
    }

    public sealed class DialogueChoice
    {
        public DialogueChoice(
            string lineKey,
            string next = null,
            IReadOnlyList<StoryFlagCondition> conditions = null,
            IReadOnlyList<StoryFlagChange> changes = null)
        {
            LineKey = SpecLists.Id(lineKey, nameof(lineKey));
            Next = SpecGuard.ReferenceId(next);
            Conditions = conditions == null ? Array.Empty<StoryFlagCondition>() : (IReadOnlyList<StoryFlagCondition>)Array.AsReadOnly(Copy(conditions, nameof(conditions)));
            Changes = changes == null ? Array.Empty<StoryFlagChange>() : (IReadOnlyList<StoryFlagChange>)Array.AsReadOnly(Copy(changes, nameof(changes)));
        }

        public string LineKey { get; }

        // 空なら会話を終える。
        public string Next { get; }

        // すべてを満たすときだけ出す。
        public IReadOnlyList<StoryFlagCondition> Conditions { get; }

        // 書いた順に変える。
        public IReadOnlyList<StoryFlagChange> Changes { get; }

        private static T[] Copy<T>(IReadOnlyList<T> items, string name)
            where T : class
        {
            var copy = new T[items.Count];
            for (var i = 0; i < copy.Length; i++)
            {
                copy[i] = items[i] ?? throw new ArgumentException(name + " must not contain null", name);
            }

            return copy;
        }
    }
}

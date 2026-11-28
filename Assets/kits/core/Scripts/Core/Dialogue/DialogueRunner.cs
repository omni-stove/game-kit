using System;
using System.Collections.Generic;

namespace GameKit.Core
{
    public sealed class DialogueRunner
    {
        private readonly StoryFlagRules _rules;

        public DialogueRunner(DialogueDefinition dialogue, StoryFlags flags, StoryFlagRules rules = null)
        {
            Dialogue = dialogue ?? throw new ArgumentNullException(nameof(dialogue));
            Flags = flags ?? throw new ArgumentNullException(nameof(flags));
            _rules = rules ?? StoryFlagRules.Default;
            CheckKeys(dialogue, _rules);
            Current = dialogue.FindNode(dialogue.Start);
        }

        public event Action<DialogueNode> NodeEntered;

        public event Action Finished;

        public DialogueDefinition Dialogue { get; }

        public StoryFlags Flags { get; }

        // 終えていれば null
        public DialogueNode Current { get; private set; }

        public bool IsFinished => Current == null;

        // 選ぶまでにフラグが変わっても出す選択肢が合うよう、覚えておかずに毎回フラグから選び直す。
        public IReadOnlyList<DialogueChoice> Choices
        {
            get
            {
                if (Current == null)
                {
                    return Array.Empty<DialogueChoice>();
                }

                var available = new List<DialogueChoice>(Current.Choices.Count);
                foreach (var choice in Current.Choices)
                {
                    if (_rules.PassesAll(Flags, choice.Conditions))
                    {
                        available.Add(choice);
                    }
                }

                return available;
            }
        }

        public DialogueRefusal Advance()
        {
            if (Current == null)
            {
                return DialogueRefusal.Finished;
            }

            if (Choices.Count > 0)
            {
                return DialogueRefusal.ChoiceRequired;
            }

            MoveTo(Current.Next);
            return DialogueRefusal.None;
        }

        // index は Choices の中の番号で、節に書いた全部の選択肢の中の番号ではない。
        public DialogueRefusal Choose(int index)
        {
            if (Current == null)
            {
                return DialogueRefusal.Finished;
            }

            var choices = Choices;
            if (index < 0 || index >= choices.Count)
            {
                return DialogueRefusal.UnknownChoice;
            }

            var choice = choices[index];
            foreach (var change in choice.Changes)
            {
                _rules.Apply(Flags, change);
            }

            MoveTo(choice.Next);
            return DialogueRefusal.None;
        }

        private void MoveTo(string next)
        {
            Current = next.Length == 0 ? null : Dialogue.FindNode(next);
            if (Current == null)
            {
                Finished?.Invoke();
            }
            else
            {
                NodeEntered?.Invoke(Current);
            }
        }

        // 会話の途中で知らないキーに当たって止まらないよう、始める前に全部の節を確かめる。
        private static void CheckKeys(DialogueDefinition dialogue, StoryFlagRules rules)
        {
            foreach (var node in dialogue.Nodes)
            {
                foreach (var choice in node.Choices)
                {
                    foreach (var condition in choice.Conditions)
                    {
                        if (!rules.HasComparison(condition.Comparison))
                        {
                            throw new ArgumentException(
                                "dialogue '" + dialogue.Id + "' node '" + node.Id + "' compares with the unknown key '" + condition.Comparison + "'",
                                nameof(dialogue));
                        }
                    }

                    foreach (var change in choice.Changes)
                    {
                        if (!rules.HasOperation(change.Operation))
                        {
                            throw new ArgumentException(
                                "dialogue '" + dialogue.Id + "' node '" + node.Id + "' changes with the unknown key '" + change.Operation + "'",
                                nameof(dialogue));
                        }
                    }
                }
            }
        }
    }
}

using System;
using System.Collections.Generic;

namespace GameKit.Core
{
    public sealed class DialogueRunner
    {
        private readonly StoryFlagRules _rules;
        private readonly bool _wrapSelection;

        // 選んでいる選択肢を番号でなく選択肢そのもので覚えるのは、フラグが変わって前に選択肢が増えても同じ選択肢を選び続けるため。
        private DialogueChoice _selected;

        public DialogueRunner(DialogueDefinition dialogue, StoryFlags flags, StoryFlagRules rules = null, bool wrapSelection = DialogueSpec.DefaultWrapSelection)
        {
            Dialogue = dialogue ?? throw new ArgumentNullException(nameof(dialogue));
            Flags = flags ?? throw new ArgumentNullException(nameof(flags));
            _rules = rules ?? StoryFlagRules.Default;
            _wrapSelection = wrapSelection;
            CheckKeys(dialogue, _rules);
            Current = dialogue.FindNode(dialogue.Start);
        }

        public event Action<DialogueNode> NodeEntered;

        public event Action Finished;

        public event Action<DialogueChoice> SelectionChanged;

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

        // 選んでいた選択肢が隠れたら先頭に戻すのは、出ていない選択肢を決められないようにするため。
        public int Selected
        {
            get
            {
                var choices = Choices;
                return choices.Count == 0 ? -1 : IndexIn(choices);
            }
        }

        public DialogueChoice SelectedChoice
        {
            get
            {
                var choices = Choices;
                return choices.Count == 0 ? null : choices[IndexIn(choices)];
            }
        }

        public bool Select(int index)
        {
            var choices = Choices;
            if (index < 0 || index >= choices.Count)
            {
                return false;
            }

            var choice = choices[index];
            if (index == IndexIn(choices))
            {
                _selected = choice;
                return false;
            }

            _selected = choice;
            SelectionChanged?.Invoke(choice);
            return true;
        }

        public bool MoveSelection(int step)
        {
            var choices = Choices;
            if (choices.Count == 0 || step == 0)
            {
                return false;
            }

            var target = IndexIn(choices) + step;
            target = _wrapSelection
                ? ((target % choices.Count) + choices.Count) % choices.Count
                : Math.Max(0, Math.Min(choices.Count - 1, target));
            return Select(target);
        }

        public DialogueRefusal Confirm()
        {
            if (Current == null)
            {
                return DialogueRefusal.Finished;
            }

            var choices = Choices;
            return choices.Count == 0 ? DialogueRefusal.NoChoices : Choose(IndexIn(choices));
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

        private int IndexIn(IReadOnlyList<DialogueChoice> choices)
        {
            for (var i = 0; i < choices.Count; i++)
            {
                if (choices[i] == _selected)
                {
                    return i;
                }
            }

            return 0;
        }

        private void MoveTo(string next)
        {
            _selected = null;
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

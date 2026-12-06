using System;
using System.Collections.Generic;

namespace GameKit.Core
{
    public sealed class StoryScriptSpec
    {
        // スクリプトはゲームの物語で決まり、キットに既定の物語は無いので、空を既定にする。
        public static IReadOnlyList<StoryScript> DefaultScripts { get; } = Array.Empty<StoryScript>();

        public static StoryScriptSpec Default { get; } = new StoryScriptSpec();

        public StoryScriptSpec(IReadOnlyList<StoryScript> scripts = null)
        {
            Scripts = scripts == null ? DefaultScripts : Array.AsReadOnly(SpecLists.UniqueById(scripts, s => s.Id, nameof(scripts)));
        }

        public IReadOnlyList<StoryScript> Scripts { get; }

        public StoryScript Find(string id)
        {
            return SpecLists.FindById(Scripts, s => s.Id, id);
        }
    }
}

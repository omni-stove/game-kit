using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace GameKit.Editor.Tests
{
    public sealed class HumanoidModelImportTests
    {
        private readonly List<Object> _created = new List<Object>();

        [TearDown]
        public void TearDown()
        {
            foreach (var created in _created)
            {
                Object.DestroyImmediate(created);
            }

            _created.Clear();
        }

        [Test]
        public void TheLoopedClipsOfEveryKitAreGatheredWithoutCase()
        {
            var names = HumanoidModelImport.CollectLoopedClips(new IHumanoidLoopedClips[]
            {
                new Clips("Idle", "Walk"),
                new Clips("walk", null, string.Empty, "Swim"),
                null,
                new Clips(null),
            });

            Assert.That(names, Is.EquivalentTo(new[] { "Idle", "Walk", "Swim" }));
            Assert.That(names.Contains("IDLE"), Is.True);
            Assert.Throws<System.ArgumentNullException>(() => HumanoidModelImport.CollectLoopedClips(null));
        }

        [Test]
        public void TheDeepestFolderMatchesAndOthersAreLeftAlone()
        {
            var characters = new HumanoidModelFolder { Folder = "Assets/Game/Characters" };
            var mixamo = new HumanoidModelFolder { Folder = "Assets/Game/Characters/Mixamo/", AvatarSourcePath = "Assets/Game/Characters/Mixamo/TPose.fbx" };
            var settings = Settings(characters, mixamo);

            Assert.That(HumanoidModelImport.Match(new[] { settings }, "Assets/Game/Characters/Soldier.fbx"), Is.SameAs(characters));
            Assert.That(HumanoidModelImport.Match(new[] { settings }, "Assets/Game/Characters/Mixamo/Walk.fbx"), Is.SameAs(mixamo));
            Assert.That(HumanoidModelImport.Match(new[] { settings }, "Assets/Game/CharactersOld/Soldier.fbx"), Is.Null, "a folder matches only at its slash");
            Assert.That(HumanoidModelImport.Match(new[] { settings }, "Assets/Other/Soldier.fbx"), Is.Null);
            Assert.That(HumanoidModelImport.Match(new HumanoidModelImportSettings[0], "Assets/Game/Characters/Soldier.fbx"), Is.Null);
        }

        [Test]
        public void OnlyFilesOtherThanTheSourceCopyItsAvatar()
        {
            var mixamo = new HumanoidModelFolder { Folder = "Assets/M/", AvatarSourcePath = "Assets/M/TPose.fbx" };

            Assert.That(HumanoidModelImport.CopiesAvatar(mixamo, "Assets/M/Walk.fbx"), Is.True);
            Assert.That(HumanoidModelImport.CopiesAvatar(mixamo, "Assets/M/TPose.fbx"), Is.False);
            Assert.That(HumanoidModelImport.CopiesAvatar(new HumanoidModelFolder { Folder = "Assets/M/" }, "Assets/M/Walk.fbx"), Is.False);
        }

        [Test]
        public void TheKitsClipsAndTheExtraNamesLoop()
        {
            var folder = new HumanoidModelFolder { Folder = "Assets/M/", ExtraLoopedClips = new[] { "RunFast" } };
            var kitClips = new[] { "Walk" };

            Assert.That(HumanoidModelImport.Loops(folder, "Assets/M/walk.fbx", kitClips), Is.True, "names are matched without case");
            Assert.That(HumanoidModelImport.Loops(folder, "Assets/M/runfast.fbx", kitClips), Is.True);
            Assert.That(HumanoidModelImport.Loops(folder, "Assets/M/runfast.fbx", null), Is.True, "the extra names loop without any kit");
            Assert.That(HumanoidModelImport.Loops(folder, "Assets/M/Dead.fbx", kitClips), Is.False);
            Assert.That(HumanoidModelImport.Loops(null, "Assets/M/Walk.fbx", kitClips), Is.False);
        }

        [Test]
        public void TexturesEndingInTheSuffixAreNormalMaps()
        {
            var folder = new HumanoidModelFolder { Folder = "Assets/M/" };

            Assert.That(folder.NormalMapSuffix, Is.EqualTo("_normal"));
            Assert.That(HumanoidModelImport.IsNormalMap(folder, "Assets/M/Body_normal.png"), Is.True);
            Assert.That(HumanoidModelImport.IsNormalMap(folder, "Assets/M/Body_color.png"), Is.False);
            folder.NormalMapSuffix = string.Empty;
            Assert.That(HumanoidModelImport.IsNormalMap(folder, "Assets/M/Body_normal.png"), Is.False);
        }

        private HumanoidModelImportSettings Settings(params HumanoidModelFolder[] folders)
        {
            var settings = ScriptableObject.CreateInstance<HumanoidModelImportSettings>();
            _created.Add(settings);
            Assert.That(settings.Folders, Is.Empty, "the default imports nothing");
            settings.Folders = folders;
            return settings;
        }

        // private にして、取り込みのときに ExtensionPoints が拾わないようにする。
        private sealed class Clips : IHumanoidLoopedClips
        {
            public Clips(params string[] names)
            {
                LoopedClipNames = names;
            }

            public IEnumerable<string> LoopedClipNames { get; }
        }
    }
}

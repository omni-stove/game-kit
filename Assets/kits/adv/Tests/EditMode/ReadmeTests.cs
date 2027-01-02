using System.IO;
using System.Reflection;
using Adv.Runtime;
using GameKit.Runtime;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Adv.Tests
{
    // README の手順が触らせるメニュー・ファイル・欄が、あるかだけを見る。
    public sealed class ReadmeTests
    {
        [Test]
        public void TheFilesTheStepsCopyAreInTheKitResources()
        {
            var readme = ReadReadme();

            foreach (var path in new[] { ResourcePaths.SoundsPath, ResourcePaths.TouchControlsPath, ResourcePaths.FeedbackPath })
            {
                Assert.That(readme, Does.Contain("`Resources/" + path + ".json`"), path);
                Assert.That(Resources.Load<TextAsset>(path), Is.Not.Null, path);
            }
        }

        [Test]
        public void TheCatalogMenusTheStepsNameExist()
        {
            var readme = ReadReadme();

            Assert.That(readme, Does.Contain("**Create > GameKit > Sound Catalog**"));
            Assert.That(readme, Does.Contain("**Create > GameKit > Music Catalog**"));
            Assert.That(typeof(SoundCatalog).GetCustomAttribute<CreateAssetMenuAttribute>().menuName, Is.EqualTo("GameKit/Sound Catalog"));
            Assert.That(typeof(MusicCatalog).GetCustomAttribute<CreateAssetMenuAttribute>().menuName, Is.EqualTo("GameKit/Music Catalog"));
        }

        [Test]
        public void TheFieldsTheStepsFillExist()
        {
            var bootstrap = new GameObject("Adv").AddComponent<Bootstrap>();
            var sounds = ScriptableObject.CreateInstance<SoundCatalog>();
            var music = ScriptableObject.CreateInstance<MusicCatalog>();
            try
            {
                var fields = new SerializedObject(bootstrap);
                foreach (var field in new[] { "_soundCatalog", "_musicCatalog", "_soundTuning", "_touchControls", "_feedback" })
                {
                    Assert.That(fields.FindProperty(field), Is.Not.Null, field);
                }

                Assert.That(new SerializedObject(sounds).FindProperty("_clips"), Is.Not.Null);
                var musicFields = new SerializedObject(music);
                foreach (var field in new[] { "_menu", "_match", "_defeat", "_matchEnd" })
                {
                    Assert.That(musicFields.FindProperty(field), Is.Not.Null, field);
                }
            }
            finally
            {
                Object.DestroyImmediate(bootstrap.gameObject);
                Object.DestroyImmediate(sounds);
                Object.DestroyImmediate(music);
            }
        }

        private static string ReadReadme()
        {
            for (var directory = new DirectoryInfo(Directory.GetCurrentDirectory()); directory != null; directory = directory.Parent)
            {
                var path = Path.Combine(directory.FullName, "Assets", "kits", "adv", "README.md");
                if (File.Exists(path))
                {
                    return File.ReadAllText(path);
                }
            }

            Assert.Ignore("Assets/kits/adv exists only in the game-kit repository, not in a project that installs the package");
            return null;
        }
    }
}

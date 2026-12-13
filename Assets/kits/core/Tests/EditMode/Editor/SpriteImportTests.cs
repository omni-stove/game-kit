using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace GameKit.Editor.Tests
{
    public sealed class SpriteImportTests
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
        public void TheDefaultsAreForPixelArt()
        {
            var folder = new SpriteImportFolder();

            Assert.That(folder.Sprite, Is.True);
            Assert.That(folder.FilterMode, Is.EqualTo(FilterMode.Point));
            Assert.That(folder.Mipmaps, Is.False);
            Assert.That(folder.Compressed, Is.False);
            Assert.That(folder.PixelsPerUnit, Is.EqualTo(100f));
            Assert.That(folder.BuildsAtlas, Is.True);
            Assert.That(folder.AtlasPadding, Is.EqualTo(2));
        }

        [Test]
        public void TheLongestFolderMatches()
        {
            var sprites = new SpriteImportFolder { Folder = "Assets/Game/Sprites" };
            var ui = new SpriteImportFolder { Folder = "Assets/Game/Sprites/UI/", FilterMode = FilterMode.Bilinear };
            var settings = new[] { Settings(ui), Settings(sprites) };

            Assert.That(SpriteImport.Match(settings, "Assets/Game/Sprites/Hero.png", TextureImporterType.Default), Is.SameAs(sprites));
            Assert.That(SpriteImport.Match(settings, "Assets/Game/Sprites/UI/Button.png", TextureImporterType.Default), Is.SameAs(ui));
            Assert.That(SpriteImport.Match(settings, "Assets/Game/Sprites/UI/Icons/Coin.png", TextureImporterType.Sprite), Is.SameAs(ui));
        }

        [Test]
        public void ATextureOutsideEveryFolderIsLeftAlone()
        {
            var settings = new[] { Settings(new SpriteImportFolder { Folder = "Assets/Game/Sprites/" }, null, new SpriteImportFolder()) };

            Assert.That(SpriteImport.Match(settings, "Assets/Game/SpritesOld/Hero.png", TextureImporterType.Default), Is.Null, "a folder matches only at its slash");
            Assert.That(SpriteImport.Match(settings, "Assets/Other/Hero.png", TextureImporterType.Default), Is.Null);
            Assert.That(SpriteImport.Match(new SpriteImportSettings[0], "Assets/Game/Sprites/Hero.png", TextureImporterType.Default), Is.Null);
            Assert.That(SpriteImport.Match(null, "Assets/Game/Sprites/Hero.png", TextureImporterType.Default), Is.Null);
            Assert.That(SpriteImport.Match(settings, string.Empty, TextureImporterType.Default), Is.Null);
        }

        [Test]
        public void NormalMapsAreSkipped()
        {
            var settings = new[] { Settings(new SpriteImportFolder { Folder = "Assets/Game/Sprites/" }) };

            Assert.That(SpriteImport.Match(settings, "Assets/Game/Sprites/Hero_normal.png", TextureImporterType.NormalMap), Is.Null);
        }

        [Test]
        public void SpriteImportRunsAfterHumanoidModelImport()
        {
            Assert.That(new SpriteImport().GetPostprocessOrder(), Is.GreaterThan(new HumanoidModelImport().GetPostprocessOrder()));
        }

        [Test]
        public void TheAtlasSitsBesideItsFolder()
        {
            Assert.That(SpriteAtlasBuilder.AtlasPath("Assets/Game/Sprites/", false), Is.EqualTo("Assets/Game/Sprites.spriteatlas"));
            Assert.That(SpriteAtlasBuilder.AtlasPath("Assets/Game/Sprites", true), Is.EqualTo("Assets/Game/Sprites.spriteatlasv2"));
            Assert.That(SpriteAtlasBuilder.AtlasPath("Assets/", false), Is.Null, "no folder holds Assets itself");
            Assert.That(SpriteAtlasBuilder.AtlasPath(string.Empty, false), Is.Null);
        }

        [Test]
        public void TheV2FormatFollowsThePackerMode()
        {
            Assert.That(SpriteAtlasBuilder.UsesAtlasV2(SpritePackerMode.SpriteAtlasV2), Is.True);
            Assert.That(SpriteAtlasBuilder.UsesAtlasV2(SpritePackerMode.SpriteAtlasV2Build), Is.True);
            Assert.That(SpriteAtlasBuilder.UsesAtlasV2(SpritePackerMode.Disabled), Is.False);
            Assert.That(SpriteAtlasBuilder.UsesAtlasV2(SpritePackerMode.AlwaysOnAtlas), Is.False);
        }

        [Test]
        public void OnlySpriteFoldersWithAnAtlasAreBuiltOnce()
        {
            var sprites = new SpriteImportFolder { Folder = "Assets/Game/Sprites/" };
            var again = new SpriteImportFolder { Folder = "Assets/Game/Sprites" };
            var textures = new SpriteImportFolder { Folder = "Assets/Game/Textures/", Sprite = false };
            var noAtlas = new SpriteImportFolder { Folder = "Assets/Game/Loose/", BuildsAtlas = false };

            var folders = SpriteAtlasBuilder.AtlasFolders(new[] { Settings(sprites, textures, null), Settings(again, noAtlas, new SpriteImportFolder()) });

            Assert.That(folders, Is.EqualTo(new[] { sprites }));
            Assert.That(SpriteAtlasBuilder.AtlasFolders(null), Is.Empty);
        }

        [Test]
        public void AnAtlasTakesOnlyTheSpritesItsFolderMatches()
        {
            var sprites = new SpriteImportFolder { Folder = "Assets/Game/Sprites/" };
            var ui = new SpriteImportFolder { Folder = "Assets/Game/Sprites/UI/" };
            var settings = new[] { Settings(sprites, ui) };

            Assert.That(SpriteAtlasBuilder.BelongsTo(settings, sprites, "Assets/Game/Sprites/Hero.png", TextureImporterType.Sprite), Is.True);
            Assert.That(SpriteAtlasBuilder.BelongsTo(settings, sprites, "Assets/Game/Sprites/UI/Button.png", TextureImporterType.Sprite), Is.False, "the deeper folder has its own atlas");
            Assert.That(SpriteAtlasBuilder.BelongsTo(settings, ui, "Assets/Game/Sprites/UI/Button.png", TextureImporterType.Sprite), Is.True);
            Assert.That(SpriteAtlasBuilder.BelongsTo(settings, sprites, "Assets/Game/Sprites/Hero.png", TextureImporterType.Default), Is.False);
            Assert.That(SpriteAtlasBuilder.BelongsTo(settings, sprites, "Assets/Game/Sprites/Hero_normal.png", TextureImporterType.NormalMap), Is.False);
        }

        // README の手順が名指しするメニュー・メソッド・ログの印が、コードに実在するかだけを見る。
        [Test]
        public void TheReadmeStepsNameWhatExists()
        {
            var readme = ReadReadme();

            Assert.That(readme, Does.Contain("`Assets > Create > Game Kit > Sprite Import Settings`"));
            Assert.That(readme, Does.Contain("`" + SpriteAtlasBuilder.MenuPath.Replace("/", " > ") + "`"));
            Assert.That(readme, Does.Contain("-executeMethod " + typeof(SpriteAtlasBuilder).FullName + "." + nameof(SpriteAtlasBuilder.BuildAll)));
            Assert.That(readme, Does.Contain("`" + SpriteAtlasBuilder.LogTag + "`"));
            var menu = typeof(SpriteImportSettings).GetCustomAttributes(typeof(CreateAssetMenuAttribute), false);
            Assert.That(menu, Has.Length.EqualTo(1));
            Assert.That(((CreateAssetMenuAttribute)menu[0]).menuName, Is.EqualTo("Game Kit/Sprite Import Settings"));
        }

        private SpriteImportSettings Settings(params SpriteImportFolder[] folders)
        {
            var settings = ScriptableObject.CreateInstance<SpriteImportSettings>();
            _created.Add(settings);
            Assert.That(settings.Folders, Is.Empty, "the default imports nothing");
            settings.Folders = folders;
            return settings;
        }

        private static string ReadReadme()
        {
            for (var directory = new DirectoryInfo(Directory.GetCurrentDirectory()); directory != null; directory = directory.Parent)
            {
                var path = Path.Combine(directory.FullName, "Assets", "kits", "core", "README.md");
                if (File.Exists(path))
                {
                    return File.ReadAllText(path);
                }
            }

            Assert.Ignore("Assets/kits/core/README.md exists only in the game-kit repository, not in a project that installs the package");
            return null;
        }
    }
}

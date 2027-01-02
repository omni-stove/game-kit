using System.Linq;
using GameKit.Samples.Arena.Core;
using GameKit.Samples.Arena.Runtime;
using GameKit.Runtime;
using NUnit.Framework;
using UnityEngine;

namespace GameKit.Samples.Arena.Tests
{
    public sealed class ResourcePathsTests
    {
        [Test]
        public void TheFolderIsNamedAfterTheSample()
        {
            Assert.That(ResourcePaths.Folder, Is.EqualTo("GameKitArena"));
            Assert.That(ResourcePaths.TournamentPath, Is.EqualTo("GameKitArena/tournament"));
        }

        [Test]
        public void EveryPathIsADistinctFileInTheSampleFolder()
        {
            var paths = new[]
            {
                ResourcePaths.TuningPath, ResourcePaths.PartsPath, ResourcePaths.RobotsPath, ResourcePaths.StarterPath, ResourcePaths.StagesPath,
                ResourcePaths.InputActionsPath, ResourcePaths.BehaviorsPath, ResourcePaths.TournamentPath, ResourcePaths.SoundsPath, ResourcePaths.FeedbackPath,
            };

            Assert.That(paths, Is.Unique);
            foreach (var path in paths)
            {
                Assert.That(path, Does.StartWith(ResourcePaths.Folder + "/"));
                Assert.That(path, Does.Not.EndWith(".json"), "Resources.Load takes the path without its extension");
            }
        }

        [Test]
        public void TheDataFilesNameEveryPathOnce()
        {
            var expected = new[]
            {
                ResourcePaths.TuningPath, ResourcePaths.PartsPath, ResourcePaths.RobotsPath, ResourcePaths.StagesPath, ResourcePaths.BehaviorsPath,
                ResourcePaths.StarterPath, ResourcePaths.TournamentPath, ResourcePaths.InputActionsPath, ResourcePaths.SoundsPath, ResourcePaths.FeedbackPath,
            };

            Assert.That(ResourcePaths.DataFiles.Select(name => KitDataPaths.PathIn(ResourcePaths.Folder, name)), Is.EqualTo(expected));
            Assert.That(ResourcePaths.NewFiles().Names, Is.EqualTo(ResourcePaths.DataFiles));
            Assert.That(ResourcePaths.DataFiles.Select(name => ResourcePaths.NewFiles().IsSet(name)), Has.All.False);
        }

        [Test]
        public void TheSampleJsonIsReadFromResources()
        {
            var tuning = Resources.Load<TextAsset>(ResourcePaths.TuningPath);
            var parts = Resources.Load<TextAsset>(ResourcePaths.PartsPath);
            var robots = Resources.Load<TextAsset>(ResourcePaths.RobotsPath);
            var starter = Resources.Load<TextAsset>(ResourcePaths.StarterPath);
            var stages = Resources.Load<TextAsset>(ResourcePaths.StagesPath);
            var behaviors = Resources.Load<TextAsset>(ResourcePaths.BehaviorsPath);

            Assert.That(tuning, Is.Not.Null);
            Assert.That(parts, Is.Not.Null);
            Assert.That(robots, Is.Not.Null);
            Assert.That(starter, Is.Not.Null);
            Assert.That(stages, Is.Not.Null);
            Assert.That(Resources.Load<TextAsset>(ResourcePaths.InputActionsPath), Is.Not.Null);
            Assert.That(behaviors, Is.Not.Null);
            Assert.That(SpecJson.Parse(tuning.text, tuning.name).Gravity, Is.EqualTo(Spec.DefaultGravity));
            var armory = ArmoryJson.Parse(parts.text, parts.name);
            Assert.That(armory.Contains(Armory.SturdyFrameId), Is.True);
            Assert.That(RobotsJson.Parse(robots.text, robots.name, armory).Contains(RobotCatalog.SwiftId), Is.True);
            Assert.That(HoldingsJson.ParseStarter(starter.text, starter.name, armory).Owns(Armory.SturdyFrameId), Is.True);
            Assert.That(StageJson.Parse(stages.text, stages.name)[1].Id, Is.EqualTo(StageSpec.PillarsId));
            Assert.That(GameKit.Core.BehaviorTreeJson.ParseOr(behaviors.text, behaviors.name, LockOnBrain.DefaultTrees)[1].Id, Is.EqualTo(LockOnBrain.SkirmisherId));
            var tournament = Resources.Load<TextAsset>(ResourcePaths.TournamentPath);
            Assert.That(tournament, Is.Not.Null);
            Assert.That(ArenaTournamentJson.Parse(tournament.text, tournament.name, Content.Default).Rounds[0].OpponentIds[0], Is.EqualTo(RobotCatalog.BastionId));
            var sounds = Resources.Load<TextAsset>(ResourcePaths.SoundsPath);
            Assert.That(sounds, Is.Not.Null);
            Assert.That(GameKit.Core.SoundJson.Parse(sounds.text, sounds.name).Find(ArenaCues.Fire), Is.Not.Null);
            var feedback = Resources.Load<TextAsset>(ResourcePaths.FeedbackPath);
            Assert.That(feedback, Is.Not.Null);
            Assert.That(GameKit.Core.FeedbackJson.Parse(feedback.text, feedback.name).Find(ArenaCues.KnockedDown), Is.Not.Null);
        }
    }
}

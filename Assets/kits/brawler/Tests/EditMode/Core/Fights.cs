using System.Collections.Generic;
using System.IO;
using GameKit.Core;
using NUnit.Framework;

namespace Brawler.Core.Tests
{
    internal static class Fights
    {
        public const int Players = 0;
        public const int Enemies = 1;

        public static readonly InputFrame Attack = new InputFrame(0f, 0f, attack: true);

        public static Brawl Make(SlowMotion slowMotion = SlowMotion.On, Tuning tuning = null, MoveCatalog moves = null, TimeScaleArbitration arbitration = null)
        {
            var hitStop = new HitStop(HitStopSpec.Default, arbitration ?? new TimeScaleArbitration());
            return new Brawl(tuning ?? Tuning.Default, moves ?? MoveCatalog.Default, hitStop, slowMotion, false);
        }

        public static Game MakeGame(Content content, string stageId)
        {
            var hitStop = new HitStop(HitStopSpec.Default, new TimeScaleArbitration());
            return new Game(content, stageId, hitStop, SlowMotion.On, false);
        }

        public static List<BrawlEvent> Step(Brawl brawl, params InputFrame[] inputs)
        {
            var events = new List<BrawlEvent>();
            brawl.Step(inputs, events);
            return events;
        }

        public static List<BrawlEvent> Run(Brawl brawl, int steps, params InputFrame[] inputs)
        {
            var events = new List<BrawlEvent>();
            for (var i = 0; i < steps; i++)
            {
                brawl.Step(inputs, events);
            }

            return events;
        }

        public static List<BrawlEvent> Of(List<BrawlEvent> events, BrawlEventKind kind)
        {
            return events.FindAll(e => e.Kind == kind);
        }

        // Unity はプロジェクトのルートで、dotnet は bin の下で走らせるので、両方から上へ探す。
        public static string ShippedText(string file)
        {
            foreach (var start in new[] { Directory.GetCurrentDirectory(), TestContext.CurrentContext.TestDirectory })
            {
                for (var directory = new DirectoryInfo(start); directory != null; directory = directory.Parent)
                {
                    var path = Path.Combine(directory.FullName, "Assets", "kits", "brawler", "Resources", "Brawler", file);
                    if (File.Exists(path))
                    {
                        return File.ReadAllText(path);
                    }
                }
            }

            Assert.Ignore("Assets/kits/brawler exists only in the game-kit repository, not in a project that installs the package");
            return null;
        }
    }
}

using System;
using System.IO;
using System.Linq;
using GameKit.Core;
using GameKit.Navigation;
using NUnit.Framework;

namespace Rts.Core.Tests
{
    // 声の命令のテストの試合を組む。24x16 の地面だけのマップに、青の本部を (1, 12)、赤の本部を (20, 12) に置き、北の橋の目印を (12, 2) に置く。
    // 文法はキットの Resources/Rts/voice.json をそのまま使い、出荷する文法で言い回しが通るかを確かめる。
    internal sealed class VoiceField
    {
        public static readonly Cell BlueBase = new Cell(1, 12);
        public static readonly Cell RedBase = new Cell(20, 12);
        public static readonly Cell NorthBridge = new Cell(12, 2);

        private static readonly string[] _northBridgeAliases = { "北の橋" };

        private VoiceField(Content content, Battle battle, RtsEconomy economy, Game game)
        {
            Content = content;
            Battle = battle;
            Economy = economy;
            Game = game;
        }

        public Content Content { get; }

        public Battle Battle { get; }

        public RtsEconomy Economy { get; }

        public Game Game { get; }

        public static VoiceField New(CombatSpec combat = null)
        {
            var map = new MapSpec(
                "voice",
                null,
                Battlefield.Rows(24, 16),
                null,
                Array.Empty<SiteSpec>(),
                new[]
                {
                    new StartSpec(FactionSpec.BlueId, new[] { new PlacementSpec(BuildingSpec.HeadquartersId, BlueBase) }, null),
                    new StartSpec(FactionSpec.RedId, new[] { new PlacementSpec(BuildingSpec.HeadquartersId, RedBase) }, null),
                },
                new[] { new LandmarkSpec("north_bridge", NorthBridge, "きたのはし", _northBridgeAliases, "rts.landmark.north_bridge") });
            var content = new Content(
                RulesSpec.Default, FactionSpec.Defaults, TerrainSpec.Defaults, ResourceSpec.Defaults, UnitSpec.Defaults, BuildingSpec.Defaults, new[] { map });
            return Build(content, combat);
        }

        // 既定のマップ (crossing) で組む。英語の文法は、このマップの目印の読みを voice.json に書いている。
        public static VoiceField Crossing()
        {
            return Build(Content.Default, null);
        }

        public static RtsVoiceSpec ShippedSpec(Content content)
        {
            return RtsVoiceJson.Parse(ShippedText(), "Rts/voice", content.Units, content.Buildings);
        }

        public static string ShippedText(string file = "voice.json")
        {
            foreach (var start in new[] { Directory.GetCurrentDirectory(), TestContext.CurrentContext.TestDirectory })
            {
                for (var directory = new DirectoryInfo(start); directory != null; directory = directory.Parent)
                {
                    var path = Path.Combine(directory.FullName, "Assets", "kits", "rts", "Resources", "Rts", file);
                    if (File.Exists(path))
                    {
                        return File.ReadAllText(path);
                    }
                }
            }

            throw new FileNotFoundException("the shipped " + file + " was not found above the test directory");
        }

        // 既定の一覧に、キットの Resources/Rts/maps.json のマップを合わせた内容。目印の日本語の読みはこの JSON にだけあるので、日本語で目印を呼ぶテストはこれを使う。
        public static Content ShippedMaps()
        {
            var maps = MapsJson.Parse(
                ShippedText("maps.json"), "Rts/maps", TerrainSpec.Defaults, FactionSpec.Defaults, ResourceSpec.Defaults, UnitSpec.Defaults, BuildingSpec.Defaults);
            return new Content(
                RulesSpec.Default, FactionSpec.Defaults, TerrainSpec.Defaults, ResourceSpec.Defaults, UnitSpec.Defaults, BuildingSpec.Defaults, maps);
        }

        public VoiceCommander Commander(string language = "ja", RtsVoiceSpec spec = null)
        {
            return new VoiceCommander(
                Game, FactionSpec.BlueId, spec ?? ShippedSpec(Content), new GameLanguage(language), battle: Battle, economy: Economy);
        }

        public Unit[] Spawn(VoiceCommander commander, string squadId, int count, float x, float y)
        {
            var units = Enumerable.Range(0, count)
                .Select(i => Battlefield.Spawn(Game, UnitSpec.SoldierId, FactionSpec.BlueId, x + i, y))
                .ToArray();
            commander.Squads.Assign(squadId, units.Select(unit => unit.Id).ToArray());
            return units;
        }

        public Building Base(string factionId)
        {
            return Game.Buildings.First(building => building.FactionId == factionId && building.Spec.IsBase);
        }

        private static VoiceField Build(Content content, CombatSpec combat)
        {
            var battle = new Battle(combat: combat);
            var economy = new RtsEconomy(content);
            var orders = battle.Register(economy.RegisterOrders(new OrderKinds()));
            var game = new Game(content, new MatchSetup(orders: orders, systems: new IMatchSystem[] { economy, battle }));
            return new VoiceField(content, battle, economy, game);
        }
    }
}

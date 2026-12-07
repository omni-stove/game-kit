using System.IO;
using GameKit.Core;
using NUnit.Framework;

namespace Rpg.Core.Tests
{
    public sealed class MenuJsonTests
    {
        private const string _source = "Rpg/menu.json";

        private static readonly string[] _poisonOnly = { TestMenu.Poison };

        [Test]
        public void ReadsWearersItemsShopsAndInns()
        {
            var spec = TestMenu.ReadSpec(TestMenu.ReadContent(), TestMenu.Menu);

            Assert.That(spec.CanWear(TestMenu.Robe, "mage"), Is.True);
            Assert.That(spec.CanWear(TestMenu.Robe, "hero"), Is.False);
            Assert.That(spec.CanWear(TestContent.Armor, "hero"), Is.True);
            Assert.That(spec.FindItem(TestMenu.Tonic).Target, Is.EqualTo(ItemTarget.All));
            Assert.That(spec.FindItem(TestMenu.Antidote).Cures, Is.EqualTo(_poisonOnly));
            Assert.That(spec.FindShop("village-shop").SellRate, Is.EqualTo(0.5f));
            Assert.That(spec.FindShop("village-shop").Sells(TestContent.Sword), Is.True);
            Assert.That(spec.FindInn("village-inn").Price, Is.EqualTo(30));
        }

        [Test]
        public void AMissingFileGivesAnEmptyMenu()
        {
            var spec = TestMenu.ReadSpec(TestMenu.ReadContent(), null);

            Assert.That(spec, Is.SameAs(MenuSpec.Empty));
            Assert.That(spec.CanWear(TestMenu.Robe, "hero"), Is.True);
        }

        [Test]
        public void AnUnknownMemberIsRejectedWithItsPlace()
        {
            var e = Reject("{ \"wearers\": [{ \"itemId\": \"" + TestMenu.Robe + "\", \"memberIds\": [\"mage\", \"knight\"] }] }");

            Assert.That(e.SourceName, Is.EqualTo(_source));
            Assert.That(e.Item, Is.EqualTo("wearers[0].memberIds[1]"));
            Assert.That(e.Message, Does.Contain("knight"));
        }

        [Test]
        public void LeavingOutAMemberWhoStartsWearingTheGearIsRejected()
        {
            var e = Reject("{ \"wearers\": [{ \"itemId\": \"" + TestContent.Sword + "\", \"memberIds\": [\"mage\"] }] }");

            Assert.That(e.Item, Is.EqualTo("wearers[0].memberIds"));
            Assert.That(e.Message, Does.Contain("hero"));
        }

        [Test]
        public void AFieldItemMustBeAnItemNotGear()
        {
            var e = Reject("{ \"items\": [{ \"itemId\": \"" + TestContent.Sword + "\", \"hp\": 5 }] }");

            Assert.That(e.Item, Is.EqualTo("items[0].itemId"));
        }

        [Test]
        public void AFieldItemThatDoesNothingIsRejected()
        {
            var e = Reject("{ \"items\": [{ \"itemId\": \"" + TestContent.Potion + "\" }] }");

            Assert.That(e.Item, Is.EqualTo("items[0].itemId"));
        }

        [Test]
        public void UnknownStockIsRejectedWithItsPlace()
        {
            var e = Reject("{ \"shops\": [{ \"id\": \"s\", \"stock\": [\"" + TestContent.Potion + "\", \"99999999-9999-4999-8999-999999999999\"] }] }");

            Assert.That(e.Item, Is.EqualTo("shops[0].stock[1]"));
        }

        [Test]
        public void ASellRateAboveOneIsRejected()
        {
            var e = Reject("{ \"shops\": [{ \"id\": \"s\", \"stock\": [], \"sellRate\": 1.5 }] }");

            Assert.That(e.Item, Is.EqualTo("shops[0].sellRate"));
        }

        [Test]
        public void AShopWithoutStockIsRejected()
        {
            var e = Reject("{ \"shops\": [{ \"id\": \"s\" }] }");

            Assert.That(e.Item, Is.EqualTo("shops[0].stock"));
        }

        [Test]
        public void TheSameInnTwiceIsRejected()
        {
            var e = Reject("{ \"inns\": [{ \"id\": \"inn\" }, { \"id\": \"inn\" }] }");

            Assert.That(e.Item, Is.EqualTo("inns[1].id"));
        }

        [Test]
        public void ANegativeInnPriceIsRejected()
        {
            var e = Reject("{ \"inns\": [{ \"id\": \"inn\", \"price\": -1 }] }");

            Assert.That(e.Item, Is.EqualTo("inns[0].price"));
        }

        [Test]
        public void TheShippedMenuReadsAgainstTheShippedContent()
        {
            var content = ContentJson.Read(file => new ContentSource(File.ReadAllText(PathOf(ContentFiles.NameOf(file))), ContentFiles.ResourcePathOf(file) + ".json"));
            var spec = MenuJson.Read(content, new ContentSource(File.ReadAllText(PathOf(MenuJson.FileName)), MenuJson.ResourcePath + ".json"));

            Assert.That(spec.Shops, Is.Not.Empty);
            Assert.That(spec.Inns, Is.Not.Empty);
            Assert.That(spec.Items, Is.Not.Empty);
        }

        private static TuningJsonException Reject(string text)
        {
            var content = TestMenu.ReadContent();
            return Assert.Throws<TuningJsonException>(() => TestMenu.ReadSpec(content, text));
        }

        // Unity はプロジェクトのルートで、dotnet は bin の下で走らせるので、両方から上へ探す。
        private static string PathOf(string name)
        {
            foreach (var start in new[] { Directory.GetCurrentDirectory(), TestContext.CurrentContext.TestDirectory })
            {
                for (var directory = new DirectoryInfo(start); directory != null; directory = directory.Parent)
                {
                    var path = Path.Combine(directory.FullName, "Assets", "kits", "rpg", "Resources", ContentFiles.Folder, name + ".json");
                    if (File.Exists(path))
                    {
                        return path;
                    }
                }
            }

            Assert.Ignore("Assets/kits/rpg exists only in the game-kit repository, not in a project that installs the package");
            return null;
        }
    }
}

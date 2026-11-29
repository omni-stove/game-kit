using System.Linq;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    public sealed class ConsentJsonTests
    {
        private const string _source = "consent.json";
        private static readonly string[] _ids = { "eula", "privacy", "telemetry" };
        private static readonly string[] _documentItems = { "id", "version", "titleKey", "bodyKey", "required" };

        [Test]
        public void ParseReadsEveryDocumentInOrder()
        {
            const string text = @"{
  ""documents"": [
    { ""id"": ""eula"", ""version"": 3, ""titleKey"": ""consent.eula.title"", ""bodyKey"": ""consent.eula.body"" },
    { ""id"": ""privacy"", ""version"": 2, ""titleKey"": ""consent.privacy.title"", ""bodyKey"": ""consent.privacy.body"", ""required"": true },
    { ""id"": ""telemetry"", ""version"": 1, ""titleKey"": ""consent.telemetry.title"", ""bodyKey"": ""consent.telemetry.body"", ""required"": false }
  ]
}";

            var spec = ConsentJson.Parse(text, _source);

            Assert.That(spec.Documents.Select(d => d.Id), Is.EqualTo(_ids));

            var eula = spec.Documents[0];
            Assert.That(eula.Version, Is.EqualTo(3));
            Assert.That(eula.TitleKey, Is.EqualTo("consent.eula.title"));
            Assert.That(eula.BodyKey, Is.EqualTo("consent.eula.body"));
            Assert.That(eula.Required, Is.True, "a document is required unless it says otherwise");

            Assert.That(spec.Documents[1].Version, Is.EqualTo(2));
            Assert.That(spec.Documents[1].Required, Is.True);

            var telemetry = spec.Find("telemetry");
            Assert.That(telemetry, Is.SameAs(spec.Documents[2]));
            Assert.That(telemetry.Required, Is.False);
        }

        [Test]
        public void AFileWithoutTheListReadsAsNoDocuments()
        {
            Assert.That(ConsentJson.Parse("{}", _source).Documents, Is.Empty);
            Assert.That(ConsentJson.Parse("{ \"documents\": [] }", _source).Documents, Is.Empty);
        }

        [Test]
        public void FindIsByIdAndRequireNamesTheKnownIds()
        {
            var spec = ConsentJson.Parse(
                "{ \"documents\": [ { \"id\": \"eula\", \"version\": 1, \"titleKey\": \"t\", \"bodyKey\": \"b\" } ] }", _source);

            Assert.That(spec.Find("EULA"), Is.Null, "ids are compared ordinally");
            Assert.That(spec.Find(null), Is.Null);

            var e = Assert.Throws<System.ArgumentException>(() => spec.Require("privacy"));
            Assert.That(e.Message, Does.Contain("privacy"));
            Assert.That(e.Message, Does.Contain("eula"));
        }

        [TestCase("{ \"document\": [] }", "document")]
        [TestCase("{ \"documents\": {} }", "documents")]
        [TestCase("{ \"documents\": [ { \"version\": 1, \"titleKey\": \"t\", \"bodyKey\": \"b\" } ] }", "documents[0].id")]
        [TestCase("{ \"documents\": [ { \"id\": \" \", \"version\": 1, \"titleKey\": \"t\", \"bodyKey\": \"b\" } ] }", "documents[0].id")]
        [TestCase("{ \"documents\": [ { \"id\": \"eula\", \"titleKey\": \"t\", \"bodyKey\": \"b\" } ] }", "documents[0].version")]
        [TestCase("{ \"documents\": [ { \"id\": \"eula\", \"version\": 0, \"titleKey\": \"t\", \"bodyKey\": \"b\" } ] }", "documents[0].version")]
        [TestCase("{ \"documents\": [ { \"id\": \"eula\", \"version\": 1.5, \"titleKey\": \"t\", \"bodyKey\": \"b\" } ] }", "documents[0].version")]
        [TestCase("{ \"documents\": [ { \"id\": \"eula\", \"version\": \"2\", \"titleKey\": \"t\", \"bodyKey\": \"b\" } ] }", "documents[0].version")]
        [TestCase("{ \"documents\": [ { \"id\": \"eula\", \"version\": 1, \"bodyKey\": \"b\" } ] }", "documents[0].titleKey")]
        [TestCase("{ \"documents\": [ { \"id\": \"eula\", \"version\": 1, \"titleKey\": \"\", \"bodyKey\": \"b\" } ] }", "documents[0].titleKey")]
        [TestCase("{ \"documents\": [ { \"id\": \"eula\", \"version\": 1, \"titleKey\": \"t\" } ] }", "documents[0].bodyKey")]
        [TestCase("{ \"documents\": [ { \"id\": \"eula\", \"version\": 1, \"titleKey\": \"t\", \"bodyKey\": \" \" } ] }", "documents[0].bodyKey")]
        [TestCase("{ \"documents\": [ { \"id\": \"eula\", \"version\": 1, \"titleKey\": \"t\", \"bodyKey\": \"b\", \"required\": \"yes\" } ] }", "documents[0].required")]
        [TestCase("{ \"documents\": [ { \"id\": \"eula\", \"version\": 1, \"titleKey\": \"t\", \"bodyKey\": \"b\", \"body\": \"text\" } ] }", "documents[0].body")]
        [TestCase(
            "{ \"documents\": [ { \"id\": \"eula\", \"version\": 1, \"titleKey\": \"t\", \"bodyKey\": \"b\" }, { \"id\": \"eula\", \"version\": 2, \"titleKey\": \"t\", \"bodyKey\": \"b\" } ] }",
            "documents[1].id")]
        public void ABrokenItemIsRejectedWithItsPath(string text, string item)
        {
            var e = Assert.Throws<TuningJsonException>(() => ConsentJson.Parse(text, _source));

            Assert.That(e.Item, Is.EqualTo(item));
            Assert.That(e.SourceName, Is.EqualTo(_source));
            Assert.That(e.Message, Does.Contain(_source));
        }

        [Test]
        public void TextThatIsNotJsonIsRejected()
        {
            var e = Assert.Throws<TuningJsonException>(() => ConsentJson.Parse("{ \"documents\": [", _source));

            Assert.That(e.Message, Does.Contain("not valid JSON"));
            Assert.That(e.Item, Is.Null);
        }

        [Test]
        public void TheItemNamesMatchTheConstructorArgumentsSoErrorsPointAtTheItem()
        {
            Assert.That(ConsentJson.DocumentItemNames, Is.EqualTo(_documentItems));
            Assert.That(ConsentJson.ResourcePath, Is.EqualTo("Tuning/consent"));
        }
    }
}

using System.Numerics;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class ServerDataJsonVectorTests
    {
        private const string _source = "test.json";
        private const string _kind = "test JSON";

        private static readonly string[] _known = { "p", "ps", "path" };

        [Test]
        public void ReadVector2ReadsTwoNumbers()
        {
            Assert.That(Fields("{\"p\": [1.5, -2]}").ReadVector2("p"), Is.EqualTo(new Vector2(1.5f, -2f)));
        }

        [Test]
        public void ReadVector2ReturnsNullWhenTheItemIsLeftOut()
        {
            Assert.That(Fields("{}").ReadVector2("p"), Is.Null);
        }

        [Test]
        public void ReadVector2RejectsAnArrayOfAnotherLength()
        {
            var e = Assert.Throws<ServerDataJsonException>(() => Fields("{\"p\": [1, 2, 3]}").ReadVector2("p"));

            Assert.That(e.Item, Is.EqualTo("p"));
            Assert.That(e.Message, Is.EqualTo("test JSON 'test.json' item 'p' must be an array of 2 numbers (x, y), but is an array (line 1, column 7)"));
        }

        [Test]
        public void ReadVector2NamesTheAxesItIsGiven()
        {
            var e = Assert.Throws<ServerDataJsonException>(() => Fields("{\"p\": 4}").ReadVector2("p", "x, z"));

            Assert.That(e.Message, Is.EqualTo("test JSON 'test.json' item 'p' must be an array of 2 numbers (x, z), but is the number 4 (line 1, column 7)"));
        }

        [Test]
        public void ReadVector2NamesTheElementThatIsNotANumber()
        {
            var e = Assert.Throws<ServerDataJsonException>(() => Fields("{\"p\": [1, \"a\"]}").ReadVector2("p"));

            Assert.That(e.Item, Is.EqualTo("p[1]"));
            Assert.That(e.Message, Is.EqualTo("test JSON 'test.json' item 'p[1]' must be a number, but is the string \"a\" (line 1, column 11)"));
        }

        [Test]
        public void ReadVector2RejectsNull()
        {
            var e = Assert.Throws<ServerDataJsonException>(() => Fields("{\"p\": null}").ReadVector2("p"));

            Assert.That(e.Item, Is.EqualTo("p"));
        }

        [Test]
        public void ReadVector2ListReadsEveryPointInOrder()
        {
            var points = Fields("{\"ps\": [[0, 1], [2, 3]]}").ReadVector2List("ps");

            Assert.That(points, Is.EqualTo(new[] { new Vector2(0f, 1f), new Vector2(2f, 3f) }));
        }

        [Test]
        public void ReadVector2ListReturnsNullWhenLeftOutAndEmptyWhenWrittenEmpty()
        {
            Assert.That(Fields("{}").ReadVector2List("ps"), Is.Null);
            Assert.That(Fields("{\"ps\": []}").ReadVector2List("ps"), Is.Empty);
        }

        [Test]
        public void ReadVector2ListNamesTheBadElement()
        {
            var e = Assert.Throws<ServerDataJsonException>(() => Fields("{\"ps\": [[0, 1], 5]}").ReadVector2List("ps", "x, z"));

            Assert.That(e.Item, Is.EqualTo("ps[1]"));
            Assert.That(e.Message, Is.EqualTo("test JSON 'test.json' item 'ps[1]' must be an array of 2 numbers (x, z), but is the number 5 (line 1, column 17)"));
        }

        [Test]
        public void ReadVector2ListRejectsWhatIsNotAnArray()
        {
            var e = Assert.Throws<ServerDataJsonException>(() => Fields("{\"ps\": {}}").ReadVector2List("ps"));

            Assert.That(e.Item, Is.EqualTo("ps"));
            Assert.That(e.Message, Is.EqualTo("test JSON 'test.json' item 'ps' must be an array, but is an object (line 1, column 8)"));
        }

        [Test]
        public void ReadVector3ListReadsEveryPointInOrder()
        {
            var points = Fields("{\"path\": [[0, 1, 2], [3, 4.5, -5]]}").ReadVector3List("path");

            Assert.That(points, Is.EqualTo(new[] { new Vector3(0f, 1f, 2f), new Vector3(3f, 4.5f, -5f) }));
        }

        [Test]
        public void ReadVector3ListReturnsNullWhenLeftOut()
        {
            Assert.That(Fields("{}").ReadVector3List("path"), Is.Null);
        }

        [Test]
        public void ReadVector3ListNamesTheBadElement()
        {
            var e = Assert.Throws<ServerDataJsonException>(() => Fields("{\"path\": [[0, 1]]}").ReadVector3List("path"));

            Assert.That(e.Item, Is.EqualTo("path[0]"));
            Assert.That(e.Message, Is.EqualTo("test JSON 'test.json' item 'path[0]' must be an array of 3 numbers (x, y, z), but is an array (line 1, column 11)"));
        }

        [Test]
        public void ReadVector3ListNamesTheCoordinateThatIsNotANumber()
        {
            var e = Assert.Throws<ServerDataJsonException>(() => Fields("{\"path\": [[0, 1, true]]}").ReadVector3List("path"));

            Assert.That(e.Item, Is.EqualTo("path[0][2]"));
        }

        private static ServerDataJson.Fields Fields(string text)
        {
            return new ServerDataJson.Fields(_source, _kind, ServerDataJson.ParseDocument(text, _source, _kind), string.Empty, _known);
        }
    }
}

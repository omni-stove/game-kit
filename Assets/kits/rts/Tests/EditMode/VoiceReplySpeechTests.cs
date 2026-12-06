using System;
using System.Collections.Generic;
using System.Globalization;
using GameKit.Core;
using GameKit.Runtime;
using NUnit.Framework;
using Rts.Core;
using Rts.Runtime;

namespace Rts.Tests
{
    public sealed class VoiceReplySpeechTests
    {
        private static readonly string[] _soldierAtHeadquarters = { "rts.unit.soldier", "rts.building.headquarters" };

        private readonly List<SubtitleSpeech> _spoken = new List<SubtitleSpeech>();

        [SetUp]
        public void SetUp()
        {
            _spoken.Clear();
            SpeechFeed.Spoken += _spoken.Add;
        }

        [TearDown]
        public void TearDown()
        {
            SpeechFeed.ClearSubscribers();
        }

        [Test]
        public void AReplyIsSaidInThePlayersLanguageWithTheNamesFilledIn()
        {
            var text = new Texts
            {
                { "rts.building.headquarters", "本部" },
                { "rts.unit.soldier", "兵士" },
                { "rts.voice.reply.refused.cannotProduce", "{1}では{0}を作れません" },
            };
            var reply = new VoiceReply(
                VoiceReplyKind.Refused,
                0,
                "rts.building.headquarters",
                "rts.voice.reply.refused.cannotProduce",
                refusal: VoiceOrderRefusal.CannotProduce,
                argKeys: _soldierAtHeadquarters);

            VoiceReplySpeech.Say(reply, text);

            Assert.That(_spoken, Has.Count.EqualTo(1));
            Assert.That(_spoken[0].Speaker, Is.EqualTo("本部"));
            Assert.That(_spoken[0].Text, Is.EqualTo("本部では兵士を作れません"));
        }

        [Test]
        public void AKeyWithoutTextIsSaidAsTheKey()
        {
            var reply = new VoiceReply(VoiceReplyKind.Accepted, 0, "rts.squad.bravo", "rts.voice.reply.accepted", "bravo");

            VoiceReplySpeech.Say(reply, new Texts());

            Assert.That(_spoken[0].Speaker, Is.EqualTo("rts.squad.bravo"));
            Assert.That(_spoken[0].Text, Is.EqualTo("rts.voice.reply.accepted"));
        }

        [Test]
        public void MissingArgumentsAreRefused()
        {
            var reply = new VoiceReply(VoiceReplyKind.Accepted, 0, "a", "b");

            Assert.Throws<ArgumentNullException>(() => VoiceReplySpeech.Say(null, new Texts()));
            Assert.Throws<ArgumentNullException>(() => VoiceReplySpeech.Say(reply, null));
        }

        private sealed class Texts : Dictionary<string, string>, ITextSource
        {
            public bool Contains(string key)
            {
                return ContainsKey(key);
            }

            public string Get(string key)
            {
                return this[key];
            }

            public string Format(string key, params object[] args)
            {
                return string.Format(CultureInfo.InvariantCulture, this[key], args);
            }

            public string FormatPlural(string key, PluralOperands count, params object[] args)
            {
                return Format(key, args);
            }

            public string Resolve(LocalizedText text)
            {
                return Get(text.Key);
            }
        }
    }
}

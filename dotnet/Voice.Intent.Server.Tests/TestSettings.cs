using System.Collections.Generic;
using Microsoft.Extensions.Configuration;
using NUnit.Framework;

namespace Voice.Intent.Server.Tests
{
    internal static class TestSettings
    {
        public static IConfiguration Configuration(params (string Key, string Value)[] settings)
        {
            var map = new Dictionary<string, string>();
            foreach (var (key, value) in settings)
            {
                map[VoiceIntentOptions.SectionName + ":" + key] = value;
            }

            return new ConfigurationBuilder().AddInMemoryCollection(map).Build();
        }

        public static VoiceIntentOptions Options(params (string Key, string Value)[] settings)
        {
            Assert.That(VoiceIntentOptions.TryRead(Configuration(settings), out var options, out var problem), Is.True, problem);
            return options;
        }
    }
}

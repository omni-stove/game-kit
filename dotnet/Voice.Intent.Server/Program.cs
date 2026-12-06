using System;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Builder;

namespace Voice.Intent.Server
{
    internal static class Program
    {
        public const int ExitOk = 0;

        public const int ExitMisconfigured = 3;

        public static async Task<int> Main(string[] args)
        {
            // どこから起動しても横に置いた appsettings.json を読むよう、今いるフォルダーではなく実行ファイルのフォルダーを基にする。
            var builder = WebApplication.CreateBuilder(new WebApplicationOptions { Args = args, ContentRootPath = AppContext.BaseDirectory });
            if (!VoiceIntentOptions.TryRead(builder.Configuration, out var options, out var problem))
            {
                Console.Error.WriteLine(VoiceIntentApp.LogTag + " invalid settings: " + problem);
                return ExitMisconfigured;
            }

            var apiKey = Environment.GetEnvironmentVariable(VoiceIntentOptions.ApiKeyVariable);
            if (string.IsNullOrWhiteSpace(apiKey))
            {
                Console.Error.WriteLine(VoiceIntentApp.LogTag + " set the Claude API key in the environment variable " + VoiceIntentOptions.ApiKeyVariable);
                return ExitMisconfigured;
            }

            using var model = new ClaudeIntentModel(options, apiKey);
            var app = VoiceIntentApp.Build(builder, options, model, Console.Out);
            await using (app.ConfigureAwait(false))
            {
                Console.Out.WriteLine(VoiceIntentApp.LogTag + " " + options);
                await app.RunAsync().ConfigureAwait(false);
            }

            return ExitOk;
        }
    }
}

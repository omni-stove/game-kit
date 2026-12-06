using System;
using System.IO;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;

namespace Voice.Intent.Server
{
    internal static class VoiceIntentApp
    {
        public const string LogTag = "[VoiceIntent]";

        // 起動を見張る仕組みが Claude API を呼ばずに生きているかを確かめるための道。
        public const string HealthPath = "/healthz";

        public static WebApplication Build(WebApplicationBuilder builder, VoiceIntentOptions options, IIntentModel model, TextWriter log)
        {
            ArgumentNullException.ThrowIfNull(builder);
            ArgumentNullException.ThrowIfNull(options);
            ArgumentNullException.ThrowIfNull(model);
            ArgumentNullException.ThrowIfNull(log);

            builder.WebHost.ConfigureKestrel(kestrel => kestrel.Limits.MaxRequestBodySize = options.MaxRequestBytes);
            var app = builder.Build();
            var endpoint = new VoiceIntentEndpoint(model, options, log);
            app.Lifetime.ApplicationStopped.Register(endpoint.Dispose);
            app.MapPost(options.Path, new RequestDelegate(endpoint.HandleAsync));
            app.MapGet(HealthPath, new RequestDelegate(context => context.Response.WriteAsync("ok", context.RequestAborted)));
            return app;
        }
    }
}

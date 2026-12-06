using System;
using System.Net;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using GameKit.Core;
using NUnit.Framework;
using JsonArray = System.Text.Json.Nodes.JsonArray;
using JsonNode = System.Text.Json.Nodes.JsonNode;
using JsonObject = System.Text.Json.Nodes.JsonObject;

namespace Voice.Intent.Server.Tests
{
    public sealed class ClaudeIntentModelTests
    {
        private const string _answer = "{\"intent\":\"move\",\"slots\":{\"squad\":\"alpha\",\"place\":\"north-bridge\",\"from\":null},\"confidence\":0.7}";

        private static VoiceIntentOptions Options(params (string Key, string Value)[] settings)
        {
            return TestSettings.Options(settings);
        }

        private static string Message(string text, string stopReason = "end_turn")
        {
            return new JsonObject
            {
                ["id"] = "msg_test",
                ["type"] = "message",
                ["role"] = "assistant",
                ["content"] = new JsonArray(new JsonObject { ["type"] = "text", ["text"] = text }),
                ["stop_reason"] = stopReason,
                ["usage"] = new JsonObject { ["input_tokens"] = 230, ["output_tokens"] = 25 },
            }.ToJsonString();
        }

        [Test]
        public void TheBodyAsksForStructuredOutputWithTheConfiguredModel()
        {
            using var model = new ClaudeIntentModel(Options(("Model", "claude-test-model"), ("MaxTokens", "128")), "sk-test");

            var body = model.BuildBody(TestRequests.Request());

            Assert.That(body["model"].GetValue<string>(), Is.EqualTo("claude-test-model"));
            Assert.That(body["max_tokens"].GetValue<int>(), Is.EqualTo(128));
            Assert.That(body["system"].GetValue<string>(), Is.EqualTo(VoiceIntentOptions.DefaultSystemPrompt));
            Assert.That(body["messages"][0]["role"].GetValue<string>(), Is.EqualTo("user"));
            var sent = VoiceLlmJson.ReadRequest(body["messages"][0]["content"].GetValue<string>(), "sent");
            Assert.That(sent.Text, Is.EqualTo(TestRequests.Text));
            Assert.That(body["output_config"]["format"]["type"].GetValue<string>(), Is.EqualTo("json_schema"));
            Assert.That(body["output_config"]["format"]["schema"]["properties"]["intent"], Is.Not.Null);
        }

        [Test]
        public async Task TheKeyAndVersionGoInTheHeadersAndTheTextComesBack()
        {
            using var handler = new FakeClaude(HttpStatusCode.OK, Message(_answer));
            using var model = new ClaudeIntentModel(Options(("ApiBase", "https://claude.example.com/api")), " sk-test ", handler);

            var answer = await model.ChooseAsync(TestRequests.Request(), CancellationToken.None).ConfigureAwait(false);

            Assert.That(answer.Outcome, Is.EqualTo(IntentModelOutcome.Answered));
            Assert.That(answer.Json, Is.EqualTo(_answer));
            Assert.That(answer.Detail, Is.EqualTo("tokens in=230 out=25"));
            Assert.That(handler.Uri, Is.EqualTo(new Uri("https://claude.example.com/api/v1/messages")));
            Assert.That(handler.ApiKey, Is.EqualTo("sk-test"));
            Assert.That(handler.Version, Is.EqualTo("2023-06-01"));
            Assert.That(JsonNode.Parse(handler.Body)["model"].GetValue<string>(), Is.EqualTo(VoiceIntentOptions.DefaultModel));
        }

        [Test]
        public async Task AnApiErrorFailsWithItsTypeAndMessage()
        {
            using var handler = new FakeClaude((HttpStatusCode)529, "{\"type\":\"error\",\"error\":{\"type\":\"overloaded_error\",\"message\":\"Overloaded\"}}");
            using var model = new ClaudeIntentModel(Options(), "sk-test", handler);

            var answer = await model.ChooseAsync(TestRequests.Request(), CancellationToken.None).ConfigureAwait(false);

            Assert.That(answer.Outcome, Is.EqualTo(IntentModelOutcome.Failed));
            Assert.That(answer.Detail, Is.EqualTo("Claude API HTTP 529: overloaded_error: Overloaded"));
        }

        [Test]
        public async Task NoAnswerWithinTheTimeoutIsTimedOut()
        {
            using var handler = FakeClaude.Silent();
            using var model = new ClaudeIntentModel(Options(("TimeoutSeconds", "0.05")), "sk-test", handler);

            var answer = await model.ChooseAsync(TestRequests.Request(), CancellationToken.None).ConfigureAwait(false);

            Assert.That(answer.Outcome, Is.EqualTo(IntentModelOutcome.TimedOut));
            Assert.That(answer.Detail, Is.EqualTo("Claude API gave no answer within 0.05s"));
        }

        [Test]
        public async Task AnUnreachableApiFails()
        {
            using var handler = new FakeClaude(new HttpRequestException("Name or service not known"));
            using var model = new ClaudeIntentModel(Options(), "sk-test", handler);

            var answer = await model.ChooseAsync(TestRequests.Request(), CancellationToken.None).ConfigureAwait(false);

            Assert.That(answer.Outcome, Is.EqualTo(IntentModelOutcome.Failed));
            Assert.That(answer.Detail, Is.EqualTo("Claude API is unreachable: Name or service not known"));
        }

        [Test]
        public void ARefusalBecomesNoIntent()
        {
            var answer = ClaudeIntentModel.ReadMessage(Message(string.Empty, "refusal"), 512);

            Assert.That(answer.Outcome, Is.EqualTo(IntentModelOutcome.Answered));
            Assert.That(answer.Json, Is.EqualTo(ClaudeIntentModel.NoIntentJson));
        }

        [Test]
        public void AnAnswerCutAtMaxTokensFails()
        {
            var answer = ClaudeIntentModel.ReadMessage(Message("{\"intent\":\"mo", "max_tokens"), 512);

            Assert.That(answer.Outcome, Is.EqualTo(IntentModelOutcome.Failed));
            Assert.That(answer.Detail, Is.EqualTo("Claude API stopped at max_tokens 512 before finishing the answer"));
        }

        [TestCase("not json")]
        [TestCase("[]")]
        [TestCase("{\"content\":[{\"type\":\"tool_use\"}],\"stop_reason\":\"tool_use\"}")]
        public void AMessageWithoutTextFails(string message)
        {
            Assert.That(ClaudeIntentModel.ReadMessage(message, 512).Outcome, Is.EqualTo(IntentModelOutcome.Failed));
        }

        [Test]
        public void AnEmptyKeyIsRefused()
        {
            Assert.That(() => new ClaudeIntentModel(Options(), " "), Throws.ArgumentException);
        }

        private sealed class FakeClaude : HttpMessageHandler
        {
            private readonly HttpStatusCode _status;
            private readonly string _answer;
            private readonly Exception _failure;
            private readonly bool _silent;

            public FakeClaude(HttpStatusCode status, string answer)
            {
                _status = status;
                _answer = answer;
            }

            public FakeClaude(Exception failure)
            {
                _failure = failure;
            }

            private FakeClaude()
            {
                _silent = true;
            }

            public Uri Uri { get; private set; }

            public string ApiKey { get; private set; }

            public string Version { get; private set; }

            public string Body { get; private set; }

            public static FakeClaude Silent()
            {
                return new FakeClaude();
            }

            protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
            {
                Uri = request.RequestUri;
                ApiKey = string.Join(",", request.Headers.GetValues("x-api-key"));
                Version = string.Join(",", request.Headers.GetValues("anthropic-version"));
                Body = await request.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
                if (_failure != null)
                {
                    throw _failure;
                }

                if (_silent)
                {
                    await Task.Delay(Timeout.Infinite, cancellationToken).ConfigureAwait(false);
                }

                return new HttpResponseMessage(_status) { Content = new StringContent(_answer) };
            }
        }
    }
}

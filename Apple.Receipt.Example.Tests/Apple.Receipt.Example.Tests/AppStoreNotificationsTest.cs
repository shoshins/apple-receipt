using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using Apple.Receipt.Example.Controllers;
using Apple.Receipt.Verificator.Models;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace Apple.Receipt.Example.Tests
{
    public class AppStoreNotificationsTest : IDisposable
    {
        private const string TransactionId = "2000000123";

        private readonly TestSigning _signing = new TestSigning();
        private readonly CapturingLoggerProvider _logs = new CapturingLoggerProvider();
        private readonly IHost _host;
        private readonly HttpClient _httpClient;
        private readonly string _bundleId;

        public AppStoreNotificationsTest()
        {
            _host = new HostBuilder()
                .ConfigureWebHost(webBuilder => webBuilder
                    .UseTestServer()
                    .UseEnvironment("Development")
                    .UseConfiguration(new ConfigurationBuilder()
                        .AddJsonFile("appsettings.json")
                        .Build())
                    .UseStartup<Startup>()
                    .ConfigureTestServices(services =>
                    {
                        services.PostConfigure<AppleReceiptVerificationSettings>(options =>
                        {
                            options.TrustedRootCertificates = new List<byte[]> { _signing.RootCertificate };
                            options.EnableOnlineChecks = false;
                        });
                        services.AddSingleton<ILoggerProvider>(_logs);
                    }))
                .Start();
            _httpClient = _host.GetTestClient();
            _bundleId = _host.Services.GetRequiredService<AppConfig>().AppleAppId;
        }

        [Fact]
        public async Task ValidNotificationIsAccepted()
        {
            HttpResponseMessage response = await PostAsync(SignedPayload(_bundleId));

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            Assert.Contains(_logs.Messages, message =>
                message.Contains("DID_RENEW/BILLING_RECOVERY") && message.Contains(TransactionId));
        }

        [Fact]
        public async Task TamperedSignatureIsRejected()
        {
            string signedPayload = SignedPayload(_bundleId);
            int index = signedPayload.LastIndexOf('.') + 10;
            char replacement = signedPayload[index] == 'A' ? 'B' : 'A';
            string tampered = signedPayload.Substring(0, index) + replacement + signedPayload.Substring(index + 1);

            HttpResponseMessage response = await PostAsync(tampered);

            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
            Assert.Contains(_logs.Messages, message => message.Contains("InvalidSignature"));
        }

        [Fact]
        public async Task NotificationForAnotherAppIsRejected()
        {
            HttpResponseMessage response = await PostAsync(SignedPayload("com.example.other"));

            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
            Assert.Contains(_logs.Messages, message => message.Contains("InvalidAppIdentifier"));
        }

        [Fact]
        public async Task MissingSignedPayloadIsRejected()
        {
            HttpResponseMessage response = await _httpClient.PostAsync("/apple-receipt/notifications",
                new StringContent("{}", Encoding.UTF8, "application/json"));

            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        }

        public void Dispose()
        {
            _httpClient.Dispose();
            _host.Dispose();
            _signing.Dispose();
        }

        private Task<HttpResponseMessage> PostAsync(string signedPayload) =>
            _httpClient.PostAsync("/apple-receipt/notifications", new StringContent(
                JsonSerializer.Serialize(new { signedPayload }), Encoding.UTF8, "application/json"));

        private string SignedPayload(string bundleId)
        {
            long signedDate = TestSigning.SignedDate.ToUnixTimeMilliseconds();
            string signedTransactionInfo = _signing.Sign(new
            {
                transactionId = TransactionId,
                originalTransactionId = TransactionId,
                bundleId,
                environment = "Sandbox",
                signedDate
            });
            return _signing.Sign(new
            {
                notificationType = "DID_RENEW",
                subtype = "BILLING_RECOVERY",
                notificationUUID = "00000000-0000-0000-0000-000000000001",
                version = "2.0",
                signedDate,
                data = new { bundleId, environment = "Sandbox", signedTransactionInfo }
            });
        }

        private sealed class CapturingLoggerProvider : ILoggerProvider
        {
            public ConcurrentQueue<string> Messages { get; } = new ConcurrentQueue<string>();

            public ILogger CreateLogger(string categoryName) =>
                categoryName == typeof(AppStoreNotificationsController).FullName ? new CapturingLogger(Messages) : NullLogger.Instance;

            public void Dispose()
            {
            }

            private sealed class CapturingLogger : ILogger
            {
                private readonly ConcurrentQueue<string> _messages;

                public CapturingLogger(ConcurrentQueue<string> messages) => _messages = messages;

                public IDisposable BeginScope<TState>(TState state) => null;

                public bool IsEnabled(LogLevel logLevel) => true;

                public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception exception, Func<TState, Exception, string> formatter) =>
                    _messages.Enqueue(formatter(state, exception));
            }
        }
    }
}

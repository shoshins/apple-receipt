#nullable enable

using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Security.Cryptography;
using Apple.Receipt.Verificator.Models;
using Apple.Receipt.Verificator.Models.AppStoreServer;
using Apple.Receipt.Verificator.Modules;
using Apple.Receipt.Verificator.Services;
using Apple.Receipt.Verificator.Services.Internal;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Xunit;

namespace Apple.Receipt.Verificator.Tests
{
    public class DependencyInjectionTests : IDisposable
    {
        private readonly TestChain _chain = TestChain.Create();
        private readonly ECDsa _apiKey = ECDsa.Create(ECCurve.NamedCurves.nistP256);

        public void Dispose()
        {
            _apiKey.Dispose();
            _chain.Dispose();
        }

        private void Complete(AppleReceiptVerificationSettings options)
        {
            options.IssuerId = "0f1e2d3c-4b5a-6978-8796-a5b4c3d2e1f0";
            options.KeyId = "TESTKEY001";
            options.BundleId = TestData.BundleId;
            options.PrivateKey = _apiKey.ExportPkcs8PrivateKeyPem();
            options.VerificationType = AppleReceiptVerificationType.Sandbox;
            options.EnableOnlineChecks = false;
            options.TrustedRootCertificates = new List<byte[]> { _chain.Root.Der };
        }

        private static ServiceProvider Build(Action<AppleReceiptVerificationSettings>? configure) =>
            new ServiceCollection().RegisterAppleReceiptVerificator(configure).BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true, ValidateOnBuild = true });

        [Fact]
        public void VerificationType_DefaultsToSandbox_AndProductionDataIsRejected()
        {
            using var provider = Build(options =>
            {
                options.BundleId = TestData.BundleId;
                options.EnableOnlineChecks = false;
                options.TrustedRootCertificates = new List<byte[]> { _chain.Root.Der };
            });

            Assert.Equal(AppleReceiptVerificationType.Sandbox, new AppleReceiptVerificationSettings().VerificationType);
            Assert.Equal(AppleReceiptVerificationType.Sandbox, provider.GetRequiredService<IOptions<AppleReceiptVerificationSettings>>().Value.VerificationType);
            var verifier = provider.GetRequiredService<SignedDataVerifier>();
            var exception = Assert.Throws<VerificationException>(() => verifier.VerifyAndDecodeTransaction(_chain.Sign(Jws.TransactionPayload(environment: "Production"))));
            Assert.Equal(VerificationFailure.InvalidEnvironment, exception.Reason);
        }

        [Fact]
        public void VerifyReceiptOnlyConfiguration_ResolvesTheVerifyReceiptServices()
        {
            using var provider = Build(options =>
            {
                options.VerifyReceiptSharedSecret = "shared-secret";
                options.VerificationType = AppleReceiptVerificationType.Sandbox;
                options.AllowedBundleIds = new[] { TestData.BundleId };
            });
            using var scope = provider.CreateScope();

#pragma warning disable CS0618 // Intentional use of the deprecated verifyReceipt API
            Assert.NotNull(scope.ServiceProvider.GetRequiredService<IAppleReceiptVerificatorService>());
#pragma warning restore CS0618
            Assert.NotNull(scope.ServiceProvider.GetRequiredService<IRestService>());
            Assert.NotNull(scope.ServiceProvider.GetRequiredService<IProductionRestService>());
            Assert.NotNull(scope.ServiceProvider.GetRequiredService<ISandboxRestService>());
            var exception = Assert.Throws<InvalidOperationException>(() => provider.GetRequiredService<SignedDataVerifier>());
            Assert.Contains("BundleId is required", exception.Message);
            Assert.Contains("RegisterAppleReceiptVerificator", exception.Message);
        }

        [Fact]
        public void RegisteringTwice_StillResolvesBothFlows()
        {
            var services = new ServiceCollection();
            services.RegisterAppleReceiptVerificator(Complete);
            services.RegisterAppleReceiptVerificator(Complete);
            using var provider = services.BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true, ValidateOnBuild = true });
            using var scope = provider.CreateScope();

#pragma warning disable CS0618 // Intentional use of the deprecated verifyReceipt API
            Assert.Single(services, d => d.ServiceType == typeof(IAppleReceiptVerificatorService));
            Assert.NotNull(scope.ServiceProvider.GetRequiredService<IAppleReceiptVerificatorService>());
#pragma warning restore CS0618
            Assert.Single(services, d => d.ServiceType == typeof(SignedDataVerifier));
            Assert.Single(services, d => d.ServiceType == typeof(AppStoreServerClient));
            Assert.NotNull(provider.GetRequiredService<AppStoreServerClient>());
            Assert.NotNull(provider.GetRequiredService<IHttpClientFactory>().CreateClient(AppStoreServerClient.HttpClientName));
        }

        [Fact]
        public void CompleteConfiguration_ResolvesEverythingAsSingletons()
        {
            using var provider = Build(Complete);

            Assert.NotNull(provider.GetRequiredService<SignedDataVerifier>());
            Assert.NotNull(provider.GetRequiredService<BearerTokenGenerator>());
            Assert.NotNull(provider.GetRequiredService<AppStoreServerClient>());
            Assert.Same(provider.GetRequiredService<AppStoreServerClient>(), provider.GetRequiredService<AppStoreServerClient>());
            Assert.Same(provider.GetRequiredService<SignedDataVerifier>(), provider.GetRequiredService<SignedDataVerifier>());
            Assert.Same(TimeProvider.System, provider.GetRequiredService<TimeProvider>());
            Assert.NotNull(provider.GetRequiredService<IHttpClientFactory>().CreateClient(AppStoreServerClient.HttpClientName));
        }

        [Fact]
        public void VerifierOnlyConfiguration_Works()
        {
            using var provider = Build(options =>
            {
                options.BundleId = TestData.BundleId;
                options.VerificationType = AppleReceiptVerificationType.Sandbox;
                options.EnableOnlineChecks = false;
                options.TrustedRootCertificates = new List<byte[]> { _chain.Root.Der };
            });

            var verifier = provider.GetRequiredService<SignedDataVerifier>();

            Assert.Equal("2000000101", verifier.VerifyAndDecodeTransaction(_chain.Sign(TestData.Read("transaction.json"))).TransactionId);
            var exception = Assert.Throws<InvalidOperationException>(() => provider.GetRequiredService<AppStoreServerClient>());
            Assert.Contains("IssuerId is required", exception.Message);
            Assert.Contains("KeyId is required", exception.Message);
            Assert.Contains("PrivateKey is required", exception.Message);
            Assert.Throws<InvalidOperationException>(() => provider.GetRequiredService<BearerTokenGenerator>());
        }

        [Fact]
        public void MissingOptions_GiveClearMessages()
        {
            using var provider = Build(options => options.VerificationType = AppleReceiptVerificationType.Production);

            var verifierError = Assert.Throws<InvalidOperationException>(() => provider.GetRequiredService<SignedDataVerifier>());
            Assert.Contains("BundleId is required", verifierError.Message);
            Assert.Contains("AppAppleId is required when VerificationType is Production", verifierError.Message);
            Assert.Contains("RegisterAppleReceiptVerificator", verifierError.Message);

            var clientError = Assert.Throws<InvalidOperationException>(() => provider.GetRequiredService<AppStoreServerClient>());
            Assert.Contains("call the App Store Server API", clientError.Message);
        }

        [Fact]
        public void ExistingTimeProvider_IsKept()
        {
            var time = new FakeTimeProvider(TestPki.Now);
            var services = new ServiceCollection();
            services.AddSingleton<TimeProvider>(time);
            services.RegisterAppleReceiptVerificator(Complete);
            using var provider = services.BuildServiceProvider();

            Assert.Same(time, provider.GetRequiredService<TimeProvider>());
        }

        private sealed class SingletonConsumer
        {
            public SingletonConsumer(AppStoreServerClient client, SignedDataVerifier verifier)
            {
                Client = client;
                Verifier = verifier;
            }

            public AppStoreServerClient Client { get; }

            public SignedDataVerifier Verifier { get; }
        }

        [Fact]
        public void SingletonConsumer_ResolvesWithScopeValidation()
        {
            var services = new ServiceCollection().RegisterAppleReceiptVerificator(Complete);
            services.AddSingleton<SingletonConsumer>();
            using var provider = services.BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true, ValidateOnBuild = true });

            var consumer = provider.GetRequiredService<SingletonConsumer>();

            Assert.Same(provider.GetRequiredService<AppStoreServerClient>(), consumer.Client);
            Assert.Same(provider.GetRequiredService<SignedDataVerifier>(), consumer.Verifier);
        }
    }
}

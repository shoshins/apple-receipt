using Apple.Receipt.Parser.Modules;
using Apple.Receipt.Verificator.Models;
using Apple.Receipt.Verificator.Services;
using Apple.Receipt.Verificator.Services.Internal;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;
using Refit;
using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Http;

namespace Apple.Receipt.Verificator.Modules
{
    public static class AppleReceiptVerificatorExtension
    {
        /// <summary>Name of the <see cref="IHttpClientFactory"/> client used for the App Store Server API; it can be configured further.</summary>
        public const string AppStoreServerHttpClientName = AppStoreServerClient.HttpClientName;

        private static readonly TimeSpan PooledConnectionLifetime = TimeSpan.FromMinutes(2);

        /// <summary>
        /// Registers the verification services: <see cref="IAppStoreVerificatorService"/> (singleton) for the App Store Server API,
        /// and <see cref="IAppleReceiptVerificatorService"/> (scoped) with the receipt parser for verifyReceipt.
        /// Also registers <see cref="TimeProvider.System"/> unless a <see cref="TimeProvider"/> is already registered.
        /// Settings are checked when a service is first used, so only the settings of the services in use are required.
        /// The App Store Server API uses the named HTTP client <see cref="AppStoreServerHttpClientName"/>, which can be configured further.
        /// </summary>
        public static IServiceCollection RegisterAppleReceiptVerificator(this IServiceCollection services, Action<AppleReceiptVerificationSettings>? configureOptions = null)
        {
            services.RegisterAppleReceiptParser();

            if (configureOptions != null)
            {
                services.Configure(configureOptions);
            }

            var verificationSettings = new AppleReceiptVerificationSettings();
            var appleProductionUrl = verificationSettings.ProductionUrl;
            var appleSandboxUrl = verificationSettings.SandboxUrl;
            var refitSettings = new RefitSettings(new NewtonsoftJsonContentSerializer());
            
            services.AddRefitClient<IProductionRestService>(refitSettings)
                .ConfigureHttpClient((httpClient) 
                    => httpClient.BaseAddress = new Uri(appleProductionUrl));
            
            services.AddRefitClient<ISandboxRestService>(refitSettings)
                .ConfigureHttpClient((httpClient) 
                    => httpClient.BaseAddress = new Uri(appleSandboxUrl));
            
            services.AddRefitClient<IRestService>(refitSettings)
                .ConfigureHttpClient((serviceProvider, httpClient) 
                    => httpClient.BaseAddress = new Uri(
                        serviceProvider.GetRequiredService<IOptions<AppleReceiptVerificationSettings>>()
                            .Value.VerifyUrl));

#pragma warning disable CS0618 // Intentional use of the deprecated verifyReceipt API
            services.TryAddScoped<IAppleReceiptVerificatorService, AppleReceiptVerificatorService>();
#pragma warning restore CS0618

            services.AddOptions<AppleReceiptVerificationSettings>();

            services.TryAddSingleton(TimeProvider.System);

            services.TryAddSingleton<SignedDataVerifier>(provider =>
            {
                var options = provider.GetRequiredService<IOptions<AppleReceiptVerificationSettings>>().Value;
                ThrowIfInvalid(options.GetSignedDataVerificationErrors(), "verify signed data");
                return new SignedDataVerifier(options, provider.GetRequiredService<TimeProvider>());
            });

            services.TryAddSingleton<BearerTokenGenerator>(provider =>
            {
                var options = provider.GetRequiredService<IOptions<AppleReceiptVerificationSettings>>().Value;
                ThrowIfInvalid(options.GetBearerTokenErrors(), "create App Store Server API tokens");
                return new BearerTokenGenerator(options, provider.GetRequiredService<TimeProvider>());
            });

            services.AddHttpClient(AppStoreServerClient.HttpClientName)
                .ConfigurePrimaryHttpMessageHandler(() => new SocketsHttpHandler
                {
                    PooledConnectionLifetime = PooledConnectionLifetime,
                    AutomaticDecompression = DecompressionMethods.All
                });

            services.TryAddSingleton<AppStoreServerClient>(provider =>
            {
                var options = provider.GetRequiredService<IOptions<AppleReceiptVerificationSettings>>().Value;
                ThrowIfInvalid(options.GetApiClientErrors(), "call the App Store Server API");
                var factory = provider.GetRequiredService<IHttpClientFactory>();
                return new AppStoreServerClient(
                    () => factory.CreateClient(AppStoreServerClient.HttpClientName),
                    provider.GetRequiredService<SignedDataVerifier>(),
                    provider.GetRequiredService<BearerTokenGenerator>(),
                    options);
            });

            services.TryAddSingleton<IAppStoreVerificatorService>(provider => new AppStoreVerificatorService(
                () => provider.GetRequiredService<SignedDataVerifier>(),
                () => provider.GetRequiredService<AppStoreServerClient>()));

            return services;
        }

        private static void ThrowIfInvalid(IReadOnlyList<string> errors, string purpose)
        {
            if (errors.Count > 0)
            {
                throw new InvalidOperationException($"{nameof(AppleReceiptVerificationSettings)} is not configured to {purpose}: {string.Join(" ", errors)} Set it in {nameof(RegisterAppleReceiptVerificator)}.");
            }
        }
    }
}

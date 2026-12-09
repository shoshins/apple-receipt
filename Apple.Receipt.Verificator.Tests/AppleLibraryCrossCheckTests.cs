#nullable enable

using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Text;
using System.Threading;
using Apple.Receipt.Models.Enums.AppStoreServer;
using Apple.Receipt.Verificator.Models;
using Apple.Receipt.Verificator.Models.AppStoreServer;
using Apple.Receipt.Verificator.Services.Internal;
using Xunit;

namespace Apple.Receipt.Verificator.Tests
{
    /// <summary>
    /// Downloads the signed test data of Apple's App Store Server Library (Java) at a pinned commit and checks that this verifier
    /// accepts and rejects it as Apple's own tests expect. Nothing is stored; the data is kept in memory for the test run only.
    /// Needs network access, so it runs only with the Live category.
    /// </summary>
    public sealed class AppleLibraryDownloads : IDisposable
    {
        public const string Commit = "a9f13689908f61f706e8637259950c44e6de3175";
        private const string BaseUrl = "https://raw.githubusercontent.com/apple/app-store-server-library-java/" + Commit + "/src/test/resources/";

        private static readonly string[] Files =
        {
            "certs/testCA.der",
            "mock_signed_data/testNotification",
            "mock_signed_data/wrongBundleId",
            "mock_signed_data/missingX5CHeaderClaim",
            "mock_signed_data/transactionInfo",
            "mock_signed_data/renewalInfo",
            "mock_signed_data/legacyTransaction"
        };

        private static readonly TimeSpan DownloadTimeout = TimeSpan.FromSeconds(15);

        private readonly Dictionary<string, byte[]> _files = new Dictionary<string, byte[]>(StringComparer.Ordinal);
        private readonly Exception? _failure;
        private readonly string? _failedUrl;

        public AppleLibraryDownloads()
        {
            // One deadline for the whole download; HttpClient.Timeout alone would apply to each request separately.
            using var deadline = new CancellationTokenSource(DownloadTimeout);
            using var http = new HttpClient { Timeout = DownloadTimeout };
            foreach (var file in Files)
            {
                try
                {
                    _files[file] = http.GetByteArrayAsync(BaseUrl + file, deadline.Token).GetAwaiter().GetResult();
                }
                catch (Exception exception) when (exception is HttpRequestException || exception is OperationCanceledException)
                {
                    _failure = exception;
                    _failedUrl = BaseUrl + file;
                    return;
                }
            }
        }

        public byte[] Bytes(string file) =>
            _failure is null
                ? _files[file]
                : throw new InvalidOperationException($"Could not download {_failedUrl} within {DownloadTimeout.TotalSeconds:0} s for all files (offline or blocked): {_failure.Message}", _failure);

        public string Text(string file) => Encoding.UTF8.GetString(Bytes(file)).Trim();

        public void Dispose() => _files.Clear();
    }

    [Trait("Category", "Live")]
    public class AppleLibraryCrossCheckTests : IClassFixture<AppleLibraryDownloads>
    {
        private const string AppleTestBundleId = "com.example";
        private const long AppleTestAppAppleId = 1234;

        private readonly AppleLibraryDownloads _downloads;

        public AppleLibraryCrossCheckTests(AppleLibraryDownloads downloads)
        {
            _downloads = downloads;
        }

        private SignedDataVerifier Verifier(AppleReceiptVerificationType environment, string bundleId = AppleTestBundleId, long appAppleId = AppleTestAppAppleId) =>
            VerifierFactory.Create(_downloads.Bytes("certs/testCA.der"), environment, appAppleId, bundleId: bundleId, timeProvider: TimeProvider.System);

        private static VerificationFailure Reject(Action action) => Assert.Throws<VerificationException>(action).Reason;

        [Fact]
        public void TestNotification_IsAccepted()
        {
            using var verifier = Verifier(AppleReceiptVerificationType.Sandbox);

            var notification = verifier.VerifyAndDecodeNotification(_downloads.Text("mock_signed_data/testNotification"));

            Assert.Equal("TEST", notification.RawNotificationType);
            Assert.Equal(AppStoreEnvironment.Sandbox, notification.Data!.Environment);
        }

        [Fact]
        public void TestNotification_WrongAppAppleIdInProduction_IsInvalidAppIdentifier()
        {
            using var verifier = Verifier(AppleReceiptVerificationType.Production, appAppleId: 1235);

            Assert.Equal(VerificationFailure.InvalidAppIdentifier, Reject(() => verifier.VerifyAndDecodeNotification(_downloads.Text("mock_signed_data/testNotification"))));
        }

        [Fact]
        public void TestNotification_InProduction_IsInvalidEnvironment()
        {
            using var verifier = Verifier(AppleReceiptVerificationType.Production);

            Assert.Equal(VerificationFailure.InvalidEnvironment, Reject(() => verifier.VerifyAndDecodeNotification(_downloads.Text("mock_signed_data/testNotification"))));
        }

        [Fact]
        public void WrongBundleIdNotification_IsInvalidAppIdentifier()
        {
            using var verifier = Verifier(AppleReceiptVerificationType.Sandbox);

            Assert.Equal(VerificationFailure.InvalidAppIdentifier, Reject(() => verifier.VerifyAndDecodeNotification(_downloads.Text("mock_signed_data/wrongBundleId"))));
        }

        [Fact]
        public void MissingX5cHeader_IsRejected()
        {
            using var verifier = Verifier(AppleReceiptVerificationType.Sandbox);

            Assert.Equal(VerificationFailure.MissingCertificateChain, Reject(() => verifier.VerifyAndDecodeNotification(_downloads.Text("mock_signed_data/missingX5CHeaderClaim"))));
        }

        [Fact]
        public void Transaction_IsAccepted()
        {
            using var verifier = Verifier(AppleReceiptVerificationType.Sandbox);

            Assert.Equal(AppStoreEnvironment.Sandbox, verifier.VerifyAndDecodeTransaction(_downloads.Text("mock_signed_data/transactionInfo")).Environment);
        }

        [Fact]
        public void Transaction_WrongBundleId_IsInvalidAppIdentifier()
        {
            using var verifier = Verifier(AppleReceiptVerificationType.Sandbox, bundleId: "com.example.x");

            Assert.Equal(VerificationFailure.InvalidAppIdentifier, Reject(() => verifier.VerifyAndDecodeTransaction(_downloads.Text("mock_signed_data/transactionInfo"))));
        }

        [Fact]
        public void Transaction_InProduction_IsInvalidEnvironment()
        {
            using var verifier = Verifier(AppleReceiptVerificationType.Production);

            Assert.Equal(VerificationFailure.InvalidEnvironment, Reject(() => verifier.VerifyAndDecodeTransaction(_downloads.Text("mock_signed_data/transactionInfo"))));
        }

        [Fact]
        public void RenewalInfo_IsAccepted()
        {
            using var verifier = Verifier(AppleReceiptVerificationType.Sandbox);

            Assert.Equal(AppStoreEnvironment.Sandbox, verifier.VerifyAndDecodeRenewalInfo(_downloads.Text("mock_signed_data/renewalInfo")).Environment);
        }

        [Fact]
        public void RenewalInfo_InProduction_IsInvalidEnvironment()
        {
            using var verifier = Verifier(AppleReceiptVerificationType.Production);

            Assert.Equal(VerificationFailure.InvalidEnvironment, Reject(() => verifier.VerifyAndDecodeRenewalInfo(_downloads.Text("mock_signed_data/renewalInfo"))));
        }

        [Fact]
        public void Transaction_WithEmbeddedAppleRoot_IsUntrusted()
        {
            using var verifier = new SignedDataVerifier(VerifierFactory.Options(null, bundleId: AppleTestBundleId));

            Assert.Equal(VerificationFailure.UntrustedChain, Reject(() => verifier.VerifyAndDecodeTransaction(_downloads.Text("mock_signed_data/transactionInfo"))));
        }

        [Fact]
        public void LegacyTransaction_IsInvalidFormat()
        {
            using var verifier = Verifier(AppleReceiptVerificationType.Sandbox);

            Assert.Equal(VerificationFailure.InvalidFormat, Reject(() => verifier.VerifyAndDecodeTransaction(_downloads.Text("mock_signed_data/legacyTransaction"))));
        }
    }
}

#nullable enable

using System;
using System.Collections.Generic;
using Apple.Receipt.Verificator.Models;
using Apple.Receipt.Verificator.Services.Internal;

namespace Apple.Receipt.Verificator.Tests
{
    internal sealed class FakeRevocationChecker : IRevocationChecker
    {
        public FakeRevocationChecker(RevocationStatus status = RevocationStatus.Good)
        {
            Status = status;
        }

        public RevocationStatus Status { get; set; }

        public int Calls { get; private set; }

        public DateTimeOffset? LastCheckTime { get; private set; }

        public RevocationStatus Check(ParsedCertificate leaf, ParsedCertificate intermediate, ParsedCertificate root, DateTimeOffset now)
        {
            Calls++;
            LastCheckTime = now;
            return Status;
        }
    }

    internal static class VerifierFactory
    {
        public const string BundleId = "com.example.app";

        public static AppleReceiptVerificationSettings Options(
            IEnumerable<byte[]>? roots,
            AppleReceiptVerificationType environment = AppleReceiptVerificationType.Sandbox,
            long? appAppleId = null,
            bool onlineChecks = false,
            string bundleId = BundleId)
        {
            return new AppleReceiptVerificationSettings
            {
                BundleId = bundleId,
                VerificationType = environment,
                AppAppleId = appAppleId,
                EnableOnlineChecks = onlineChecks,
                TrustedRootCertificates = roots is null ? new List<byte[]>() : new List<byte[]>(roots)
            };
        }

        public static SignedDataVerifier Create(
            byte[]? root,
            AppleReceiptVerificationType environment = AppleReceiptVerificationType.Sandbox,
            long? appAppleId = null,
            bool onlineChecks = false,
            IRevocationChecker? revocationChecker = null,
            TimeProvider? timeProvider = null,
            string bundleId = BundleId)
        {
            return new SignedDataVerifier(
                Options(root is null ? null : new[] { root }, environment, appAppleId, onlineChecks, bundleId),
                timeProvider ?? new FakeTimeProvider(TestPki.Now),
                revocationChecker ?? new FakeRevocationChecker(RevocationStatus.Unknown));
        }
    }
}

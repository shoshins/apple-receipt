#nullable enable

using System;
using System.IO;

namespace Apple.Receipt.Verificator.Services.Internal
{
    /// <summary>
    /// Apple root certificates embedded in this library.
    /// </summary>
    internal static class AppleRootCertificates
    {
        private const string AppleRootCaG3ResourceName = "Apple.Receipt.Verificator.Resources.AppleRootCA-G3.cer";

        /// <summary>SHA-256 fingerprint (hex, upper case) of the embedded Apple Root CA - G3 certificate.</summary>
        public const string AppleRootCaG3Sha256Fingerprint = "63343ABFB89A6A03EBB57E9B3F5FA7BE7C4F5C756F3017B3A8C488C3653E9179";

        /// <summary>
        /// Returns a copy of the DER-encoded Apple Root CA - G3 certificate, as published at https://www.apple.com/certificateauthority/.
        /// </summary>
        public static byte[] GetAppleRootCaG3()
        {
            using var stream = typeof(AppleRootCertificates).Assembly.GetManifestResourceStream(AppleRootCaG3ResourceName)
                ?? throw new InvalidOperationException($"Embedded resource {AppleRootCaG3ResourceName} was not found.");
            using var buffer = new MemoryStream();
            stream.CopyTo(buffer);
            return buffer.ToArray();
        }
    }
}

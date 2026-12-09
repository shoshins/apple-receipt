#nullable enable

namespace Apple.Receipt.Verificator.Models.AppStoreServer
{
    /// <summary>
    /// Reason why signed data was rejected.
    /// </summary>
    public enum VerificationFailure
    {
        /// <summary>The input is empty or not a well-formed compact JWS with a JSON header and a JSON object payload.</summary>
        InvalidFormat = 1,

        /// <summary>The input is longer than the verifier accepts.</summary>
        InputTooLarge,

        /// <summary>The <c>alg</c> header is not ES256, or the header declares critical extensions.</summary>
        UnsupportedAlgorithm,

        /// <summary>The <c>x5c</c> header is missing or is not an array of strings.</summary>
        MissingCertificateChain,

        /// <summary>The <c>x5c</c> header does not contain exactly three certificates.</summary>
        InvalidChainLength,

        /// <summary>A certificate in <c>x5c</c> is not valid base64 or not a DER-encoded X.509 certificate, or the leaf key is not P-256.</summary>
        InvalidCertificate,

        /// <summary>The intermediate certificate was not issued by any of the trusted root certificates.</summary>
        UntrustedChain,

        /// <summary>The leaf was not issued by the intermediate, or a certificate violates basic constraints, key usage or extension rules.</summary>
        InvalidChain,

        /// <summary>The leaf or the intermediate certificate lacks the Apple marker extension.</summary>
        MissingAppleExtension,

        /// <summary>A certificate in the chain had expired at the validation time.</summary>
        CertificateExpired,

        /// <summary>A certificate in the chain was not yet valid at the validation time.</summary>
        CertificateNotYetValid,

        /// <summary>A certificate in the chain is revoked.</summary>
        CertificateRevoked,

        /// <summary>The revocation status could not be determined, for example because the OCSP responder was unreachable. Retrying later may succeed.</summary>
        RevocationCheckFailed,

        /// <summary>The JWS signature is not a valid ES256 signature by the leaf certificate.</summary>
        InvalidSignature,

        /// <summary>The payload has a malformed date, duplicate properties or a value of the wrong JSON type, or nested signed data does not belong to its container.</summary>
        InvalidPayload,

        /// <summary>The bundle ID or the app Apple ID in the payload does not match the configured value.</summary>
        InvalidAppIdentifier,

        /// <summary>The environment in the payload does not match the configured environment.</summary>
        InvalidEnvironment
    }
}

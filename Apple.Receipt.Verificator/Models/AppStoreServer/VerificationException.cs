#nullable enable

using System;

namespace Apple.Receipt.Verificator.Models.AppStoreServer
{
    /// <summary>
    /// Thrown when signed data cannot be verified. No part of the data should be used after this exception.
    /// </summary>
    public sealed class VerificationException : Exception
    {
        /// <summary>Creates the exception for the given reason.</summary>
        public VerificationException(VerificationFailure reason, string? detail = null, Exception? innerException = null)
            : base(detail is null ? $"Signed data verification failed: {reason}." : $"Signed data verification failed: {reason}. {detail}", innerException)
        {
            Reason = reason;
        }

        /// <summary>Why verification failed.</summary>
        public VerificationFailure Reason { get; }

        /// <summary>True when the failure may be temporary (revocation status could not be determined) and the same data may verify later.</summary>
        public bool IsRetryable => Reason == VerificationFailure.RevocationCheckFailed;
    }
}

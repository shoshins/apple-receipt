#nullable enable

namespace Apple.Receipt.Verificator.Models.AppStoreServer
{
    /// <summary>
    /// Error codes Apple documents for the endpoints this client calls (transaction info, transaction history and subscription statuses).
    /// Other codes are still available as <see cref="AppStoreServerApiException.ErrorCode"/>.
    /// </summary>
    public enum ApiErrorCode : long
    {
        /// <summary>4000002, documented as <c>InvalidAppIdentifierError</c>.</summary>
        InvalidAppIdentifier = 4000002,

        /// <summary>4000005, documented as <c>InvalidRequestRevisionError</c>.</summary>
        InvalidRequestRevision = 4000005,

        /// <summary>4000006, documented as <c>InvalidTransactionIdError</c>.</summary>
        InvalidTransactionId = 4000006,

        /// <summary>4000015, documented as <c>InvalidStartDateError</c>.</summary>
        InvalidStartDate = 4000015,

        /// <summary>4000016, documented as <c>InvalidEndDateError</c>.</summary>
        InvalidEndDate = 4000016,

        /// <summary>4000021, documented as <c>InvalidSortError</c>.</summary>
        InvalidSort = 4000021,

        /// <summary>4000022, documented as <c>InvalidProductTypeError</c>.</summary>
        InvalidProductType = 4000022,

        /// <summary>4000023, documented as <c>InvalidProductIdError</c>.</summary>
        InvalidProductId = 4000023,

        /// <summary>4000024, documented as <c>InvalidSubscriptionGroupIdentifierError</c>.</summary>
        InvalidSubscriptionGroupIdentifier = 4000024,

        /// <summary>4000025, documented as <c>InvalidExcludeRevokedError</c> (deprecated).</summary>
        InvalidExcludeRevoked = 4000025,

        /// <summary>4000026, documented as <c>InvalidInAppOwnershipTypeError</c>.</summary>
        InvalidInAppOwnershipType = 4000026,

        /// <summary>4000030, documented as <c>InvalidRevokedError</c>.</summary>
        InvalidRevoked = 4000030,

        /// <summary>4000031, documented as <c>InvalidStatusError</c>.</summary>
        InvalidStatus = 4000031,

        /// <summary>4000048, documented as <c>AppTransactionIdNotSupportedError</c>.</summary>
        AppTransactionIdNotSupported = 4000048,

        /// <summary>4040001, documented as <c>AccountNotFoundError</c>.</summary>
        AccountNotFound = 4040001,

        /// <summary>4040002, documented as <c>AccountNotFoundRetryableError</c>.</summary>
        AccountNotFoundRetryable = 4040002,

        /// <summary>4040003, documented as <c>AppNotFoundError</c>.</summary>
        AppNotFound = 4040003,

        /// <summary>4040004, documented as <c>AppNotFoundRetryableError</c>.</summary>
        AppNotFoundRetryable = 4040004,

        /// <summary>4040010, documented as <c>TransactionIdNotFoundError</c>.</summary>
        TransactionIdNotFound = 4040010,

        /// <summary>4290000, documented as <c>RateLimitExceededError</c>.</summary>
        RateLimitExceeded = 4290000,

        /// <summary>5000000, documented as <c>GeneralInternalError</c>.</summary>
        GeneralInternal = 5000000,

        /// <summary>5000001, documented as <c>GeneralInternalRetryableError</c>.</summary>
        GeneralInternalRetryable = 5000001
    }
}

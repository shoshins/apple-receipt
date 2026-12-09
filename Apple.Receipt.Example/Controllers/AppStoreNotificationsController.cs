using System.Text.Json.Serialization;
using Apple.Receipt.Models.AppStoreServer;
using Apple.Receipt.Verificator.Models.AppStoreServer;
using Apple.Receipt.Verificator.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;

namespace Apple.Receipt.Example.Controllers
{
    public class AppStoreNotificationRequest
    {
        [JsonPropertyName("signedPayload")]
        public string SignedPayload { get; set; }
    }

    [ApiController]
    [Route("apple-receipt")]
    public class AppStoreNotificationsController : ControllerBase
    {
        private readonly IAppStoreVerificatorService _verificator;
        private readonly ILogger<AppStoreNotificationsController> _logger;

        public AppStoreNotificationsController(IAppStoreVerificatorService verificator,
            ILogger<AppStoreNotificationsController> logger)
        {
            _verificator = verificator;
            _logger = logger;
        }

        [HttpPost("notifications")]
        public IActionResult ReceiveNotification([FromBody] AppStoreNotificationRequest request)
        {
            if (string.IsNullOrEmpty(request?.SignedPayload))
            {
                return BadRequest();
            }

            try
            {
                ResponseBodyV2DecodedPayload notification = _verificator.VerifyNotification(request.SignedPayload);
                JWSTransactionDecodedPayload transaction = null;
                JWSRenewalInfoDecodedPayload renewalInfo = null;
                if (notification.Data != null)
                {
                    transaction = _verificator.VerifyTransaction(notification.Data);
                    renewalInfo = _verificator.VerifyRenewalInfo(notification.Data);
                }

                // Update your purchase records here from notification, transaction and renewalInfo.
                // Apple can send the same notification again: skip the update when notification.NotificationUuid
                // was already processed (store it together with the state change), and still answer 200.
                _logger.LogInformation("App Store notification {NotificationType}/{Subtype}, transaction {TransactionId}",
                    notification.RawNotificationType, notification.RawSubtype, transaction?.TransactionId);
                return Ok();
            }
            catch (VerificationException e)
            {
                _logger.LogWarning(e, "App Store notification rejected: {Reason}", e.Reason);
                // 503 makes Apple send the notification again later; 400 is for data that will never verify.
                return e.IsRetryable ? StatusCode(StatusCodes.Status503ServiceUnavailable) : BadRequest();
            }
        }
    }
}

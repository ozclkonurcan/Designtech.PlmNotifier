using FirebaseAdmin.Messaging;

namespace DesigntechNotificationApp.Api.Services;

public class FcmPushService
{
    private readonly ILogger<FcmPushService> _logger;

    public FcmPushService(ILogger<FcmPushService> logger)
    {
        _logger = logger;
    }

    public async Task<bool> SendNotificationAsync(string deviceToken, string title, string body, Dictionary<string, string>? data = null)
    {
        try
        {
            var message = new Message()
            {
                Token = deviceToken,
                Notification = new Notification()
                {
                    Title = title,
                    Body = body,
                },
                Data = data ?? new Dictionary<string, string>()
            };

            string response = await FirebaseMessaging.DefaultInstance.SendAsync(message);
            _logger.LogInformation($"FCM notification sent successfully: {response}");
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to send FCM notification");
            return false;
        }
    }
}
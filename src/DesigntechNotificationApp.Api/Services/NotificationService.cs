using Microsoft.AspNetCore.SignalR;
using System.Collections.Concurrent;
using DesigntechNotificationApp.Shared.Models;
using DesigntechNotificationApp.Api.Hubs;
using DesigntechNotificationApp.Api.Interfaces;

namespace DesigntechNotificationApp.Api.Services;

    public class NotificationService : BackgroundService
    {
        private readonly IServiceProvider _serviceProvider;
        private readonly ILogger<NotificationService> _logger;
        private readonly ConcurrentDictionary<string, string> _userCredentials = new();
        private readonly string _encryptionKey;
	private readonly string _credentialsFilePath;

	public NotificationService(IServiceProvider serviceProvider, ILogger<NotificationService> logger, IConfiguration configuration)
	{
		_serviceProvider = serviceProvider;
		_logger = logger;
		_encryptionKey = configuration.GetValue<string>("EncryptionKey") ?? "DefaultKey123456789012345678901234";

		var dataDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), "DesigntechNotificationApi");
		Directory.CreateDirectory(dataDir);
		_credentialsFilePath = Path.Combine(dataDir, "credentials.json");

		LoadCredentialsFromFile(); // API başlarken şifreleri hafızaya al
	}

	protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            _logger.LogInformation("Notification Service started");

            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    await ProcessUserNotifications();
                    await Task.Delay(GetPollingInterval(), stoppingToken);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error in notification service main loop");
                    await Task.Delay(5000, stoppingToken);
                }
            }

            _logger.LogInformation("Notification Service stopped");
        }

        private async Task ProcessUserNotifications()
        {
            using var scope = _serviceProvider.CreateScope();
            var userSessionService = scope.ServiceProvider.GetRequiredService<UserSessionService>();
		var windchillService = scope.ServiceProvider.GetRequiredService<IWindchillService>();
		var userDataService = scope.ServiceProvider.GetRequiredService<UserDataService>();
            var hubContext = scope.ServiceProvider.GetRequiredService<IHubContext<NotificationHub>>();
            var fcmPushService = scope.ServiceProvider.GetRequiredService<FcmPushService>();

            var activeSessions = await userSessionService.GetActiveSessionsAsync();
            _logger.LogInformation($"Processing notifications for {activeSessions.Count} active users");

            foreach (var session in activeSessions)
            {
                _logger.LogInformation($"Active session: {session.Username}, Polling: {session.IsPollingActive}, Token: {(string.IsNullOrEmpty(session.PushToken) ? "NONE" : "EXISTS")}");
            }

            var tasks = activeSessions.Select(session => ProcessUserNotification(
                session, windchillService, userDataService, hubContext, userSessionService, fcmPushService));

            await Task.WhenAll(tasks);
        }

        private async Task ProcessUserNotification(
            UserSession session,
			IWindchillService windchillService,
            UserDataService userDataService,
            IHubContext<NotificationHub> hubContext,
            UserSessionService userSessionService,
            FcmPushService fcmPushService)
        {
            try
            {
                // Kullanıcı credential'ını al
                if (!_userCredentials.TryGetValue(session.Username, out var encryptedPassword))
                {
                    _logger.LogWarning($"No credentials found for user: {session.Username}");
                    return;
                }

                var password = DecryptPassword(encryptedPassword);

                // Windchill API'den yeni verileri al
                var currentWorkItems = await windchillService.GetUserWorkItemsAsync(session.Username, password);

                // Değişiklikleri kontrol et
                var notification = await userDataService.CompareAndGetChangesAsync(session.Username, currentWorkItems);

                if (notification != null)
                {
					_logger.LogInformation($"🚨 SİNYAL TETİKLENİYOR... Username: {session.Username}");

					await hubContext.Clients.All.SendAsync("WorkItemsUpdated");

					// SignalR ile bildirim gönder (sadece aktif bağlantı varsa)
					if (session.IsActive && session.IsPollingActive)
                    {
                        await hubContext.Clients.Group($"User_{session.Username}")
                            .SendAsync("WorkItemsUpdated", notification);
                    }

                    // CRITICAL: Push notification her durumda gönder (token varsa)
                    if (!string.IsNullOrEmpty(session.PushToken))
                    {
                        await SendPushNotificationAsync(session, notification, fcmPushService);
                    }

                    _logger.LogInformation($"Notification sent to user {session.Username}: {notification.NewItems.Count} new, {notification.UpdatedItems.Count} updated");
                }

                // Kullanıcı aktivitesini güncelle
                await userSessionService.UpdateUserActivityAsync(session.Username);

                // Hata sayacını sıfırla
                session.PollingErrorCount = 0;
                session.LastError = null;
            }
            catch (Exception ex)
            {
                session.PollingErrorCount++;
                session.LastError = ex.Message;

                _logger.LogError(ex, $"Error processing notification for user: {session.Username} (Error count: {session.PollingErrorCount})");

                // Çok fazla hata varsa sadece SignalR polling'i durdur, push token'ı koru
                if (session.PollingErrorCount >= 5)
                {
                    session.IsPollingActive = false;
                    _logger.LogWarning($"SignalR polling disabled for user {session.Username} due to repeated errors, but push notifications will continue");

                    // Kullanıcıya hata bildir (hem SignalR hem push)
                    var errorMessage = new
                    {
                        message = "Polling durduruldu - çok fazla hata oluştu",
                        errorCount = session.PollingErrorCount,
                        lastError = session.LastError,
                        timestamp = DateTime.Now
                    };

                    if (session.IsActive)
                    {
                        await hubContext.Clients.Group($"User_{session.Username}")
                            .SendAsync("PollingError", errorMessage);
                    }

                    // Push notification ile de hata bildir
                    if (!string.IsNullOrEmpty(session.PushToken))
                    {
                        var errorData = new Dictionary<string, string>
                        {
                            ["type"] = "error",
                            ["errorCount"] = session.PollingErrorCount.ToString()
                        };

                        await fcmPushService.SendNotificationAsync(
                            session.PushToken,
                            "Bildirim Hatası",
                            "Çok fazla hata nedeniyle realtime bildirimler durduruldu, push bildirimler devam edecek",
                            errorData
                        );
                    }
                }
            }
        }

        private async Task SendPushNotificationAsync(UserSession session, NotificationMessage notification, FcmPushService fcmPushService)
        {
            try
            {
                if (string.IsNullOrEmpty(session.PushToken))
                {
                    _logger.LogDebug($"No push token for user: {session.Username}");
                    return;
                }

                string title;
                string body;
                string notificationType;

                if (notification.NewItems.Any())
                {
                    var count = notification.NewItems.Count;
                    title = "Yeni İş Emri";
                    body = count == 1
                        ? $"1 yeni iş emriniz var: {notification.NewItems.First().Activity?.Name ?? "İş Emri Formunu Tamamlayınız"}"
                        : $"{count} yeni iş emriniz var";
                    notificationType = "new_workitem";
                }
                else
                {
                    var count = notification.UpdatedItems.Count;
                    title = "İş Emri Güncellendi";
                    body = count == 1
                        ? "1 iş emriniz güncellendi"
                        : $"{count} iş emriniz güncellendi";
                    notificationType = "updated_workitem";
                }

                var pushData = new Dictionary<string, string>
                {
                    ["type"] = notificationType,
                    ["newCount"] = notification.NewItems.Count.ToString(),
                    ["updatedCount"] = notification.UpdatedItems.Count.ToString(),
                    ["totalCount"] = notification.TotalCount.ToString(),
                    ["timestamp"] = notification.Timestamp.ToString("O"),
                    ["screen"] = "workitems"
                };

                var success = await fcmPushService.SendNotificationAsync(
                    session.PushToken,
                    title,
                    body,
                    pushData
                );

                if (success)
                {
                    _logger.LogInformation($"FCM notification sent successfully to user: {session.Username}");
                }
                else
                {
                    _logger.LogWarning($"Failed to send FCM notification to user: {session.Username}");
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error sending FCM notification to user: {session.Username}");
            }
        }

	public async Task RegisterUserCredentials(string username, string password)
	{
		var encryptedPassword = EncryptPassword(password);
		_userCredentials.AddOrUpdate(username, encryptedPassword, (key, old) => encryptedPassword);
		_logger.LogInformation($"Credentials registered for user: {username}");

		await SaveCredentialsToFile(); // YENİ EKLEDİK
	}

	public async Task RemoveUserCredentials(string username)
	{
		_userCredentials.TryRemove(username, out _);
		_logger.LogInformation($"Credentials removed for user: {username}");

		await SaveCredentialsToFile(); // YENİ EKLEDİK
	}

	// Test push notification gönder
	public async Task SendTestPushNotificationAsync(string username)
        {
            try
            {
                using var scope = _serviceProvider.CreateScope();
                var userSessionService = scope.ServiceProvider.GetRequiredService<UserSessionService>();
                var fcmPushService = scope.ServiceProvider.GetRequiredService<FcmPushService>();

                var pushTokens = await userSessionService.GetUserPushTokensAsync(username);

                if (!pushTokens.Any())
                {
                    _logger.LogWarning($"No push tokens found for user: {username}");
                    return;
                }

                foreach (var token in pushTokens)
                {
                    var testData = new Dictionary<string, string>
                    {
                        ["type"] = "test",
                        ["timestamp"] = DateTime.Now.ToString("O")
                    };

                    await fcmPushService.SendNotificationAsync(
                        token,
                        "Test Bildirimi",
                        "Bu bir test bildirimidir. Push notification sistemi çalışıyor!",
                        testData
                    );
                }

                _logger.LogInformation($"Test push notification sent to user: {username}");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error sending test push notification to user: {username}");
            }
        }

        private int GetPollingInterval()
        {
            using var scope = _serviceProvider.CreateScope();
            var configService = scope.ServiceProvider.GetRequiredService<ConfigService>();
            var config = configService.GetPollingConfig();
            return (config?.IntervalSeconds ?? 10) * 1000;
        }

        private string EncryptPassword(string password)
        {
            var data = System.Text.Encoding.UTF8.GetBytes(password);
            var key = System.Text.Encoding.UTF8.GetBytes(_encryptionKey.Substring(0, 32));

            using var aes = System.Security.Cryptography.Aes.Create();
            aes.Key = key;
            aes.GenerateIV();

            using var encryptor = aes.CreateEncryptor();
            var encrypted = encryptor.TransformFinalBlock(data, 0, data.Length);

            var result = new byte[aes.IV.Length + encrypted.Length];
            aes.IV.CopyTo(result, 0);
            encrypted.CopyTo(result, aes.IV.Length);

            return Convert.ToBase64String(result);
        }

        private string DecryptPassword(string encryptedPassword)
        {
            var data = Convert.FromBase64String(encryptedPassword);
            var key = System.Text.Encoding.UTF8.GetBytes(_encryptionKey.Substring(0, 32));

            using var aes = System.Security.Cryptography.Aes.Create();
            aes.Key = key;

            var iv = new byte[16];
            var encrypted = new byte[data.Length - 16];
            Array.Copy(data, 0, iv, 0, 16);
            Array.Copy(data, 16, encrypted, 0, encrypted.Length);
            aes.IV = iv;

            using var decryptor = aes.CreateDecryptor();
            var decrypted = decryptor.TransformFinalBlock(encrypted, 0, encrypted.Length);

            return System.Text.Encoding.UTF8.GetString(decrypted);
        }



	private void LoadCredentialsFromFile()
	{
		try
		{
			if (File.Exists(_credentialsFilePath))
			{
				var json = File.ReadAllText(_credentialsFilePath);
				var creds = System.Text.Json.JsonSerializer.Deserialize<Dictionary<string, string>>(json);
				if (creds != null)
				{
					foreach (var kvp in creds)
					{
						_userCredentials.TryAdd(kvp.Key, kvp.Value);
					}
					_logger.LogInformation($"Dosyadan {creds.Count} kullanıcının şifresi yüklendi.");
				}
			}
		}
		catch (Exception ex)
		{
			_logger.LogError(ex, "Şifre dosyası okunurken hata oluştu.");
		}
	}

	private async Task SaveCredentialsToFile()
	{
		try
		{
			var creds = _userCredentials.ToDictionary(kvp => kvp.Key, kvp => kvp.Value);
			var json = System.Text.Json.JsonSerializer.Serialize(creds, new System.Text.Json.JsonSerializerOptions { WriteIndented = true });
			await File.WriteAllTextAsync(_credentialsFilePath, json);
		}
		catch (Exception ex)
		{
			_logger.LogError(ex, "Şifreler dosyaya kaydedilirken hata oluştu.");
		}
	}
}



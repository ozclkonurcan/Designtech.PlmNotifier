using System.Collections.Concurrent;
using System.Text.Json;

namespace DesigntechNotificationApp.Api.Services
{
    public class UserSessionService
    {
        private readonly ConcurrentDictionary<string, UserSession> _userSessions = new();
        private readonly ILogger<UserSessionService> _logger;
        private readonly string _sessionFilePath;

        public UserSessionService(ILogger<UserSessionService> logger)
        {
            _logger = logger;
            var dataDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), "DesNotificationMobileApi");
            //var dataDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), "DesNotificationApi");
            Directory.CreateDirectory(dataDir);
            _sessionFilePath = Path.Combine(dataDir, "sessions.json");

            LoadSessionsFromFile();
        }

        #region Session Settings

        private void LoadSessionsFromFile()
        {
            try
            {
                if (File.Exists(_sessionFilePath))
                {
                    var json = File.ReadAllText(_sessionFilePath);
                    var sessions = JsonSerializer.Deserialize<Dictionary<string, UserSession>>(json);
                    if (sessions != null)
                    {
                        foreach (var kvp in sessions)
                        {
                            _userSessions.TryAdd(kvp.Key, kvp.Value);
                        }
                        _logger.LogInformation($"Loaded {sessions.Count} sessions from file");
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading sessions from file");
            }
        }

        private async Task SaveSessionsToFile()
        {
            try
            {
                var sessions = _userSessions.ToDictionary(kvp => kvp.Key, kvp => kvp.Value);
                var json = JsonSerializer.Serialize(sessions, new JsonSerializerOptions { WriteIndented = true });
                await File.WriteAllTextAsync(_sessionFilePath, json);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error saving sessions to file");
            }
        }

        #endregion

        public async Task AddUserSessionAsync(string username, string connectionId)
        {
            var session = new UserSession
            {
                Username = username,
                ConnectionId = connectionId,
                LoginTime = DateTime.Now,
                LastActivity = DateTime.Now,
                IsActive = true,
                IsPollingActive = true
            };

            _userSessions.AddOrUpdate(username, session, (key, existing) =>
            {
                existing.ConnectionId = connectionId;
                existing.LastActivity = DateTime.Now;
                existing.IsActive = true;
                existing.IsPollingActive = true; // MOBILE LOGIN'DE FORCE TRUE
                return existing;
            });

            _logger.LogInformation($"User session added/updated: {username} -> {connectionId}");
            await SaveSessionsToFile();
        }

        public async Task RemoveUserSessionAsync(string username, string connectionId)
        {
            if (_userSessions.TryGetValue(username, out var session) && session.ConnectionId == connectionId)
            {
                session.IsActive = false;
                // CRITICAL: Push token varsa polling'i aktif tut
                if (!string.IsNullOrEmpty(session.PushToken))
                {
                    session.IsPollingActive = true; // Push için aktif tut
                    _logger.LogInformation($"User session deactivated but polling kept active for push: {username}");
                }
                else
                {
                    session.IsPollingActive = false;
                    _logger.LogInformation($"User session fully deactivated: {username}");
                }
            }
            await SaveSessionsToFile();
        }

        public async Task<UserSession?> GetUserSessionAsync(string username)
        {
            _userSessions.TryGetValue(username, out var session);
            return await Task.FromResult(session);
        }

        // CRITICAL CHANGE: Push token varsa notification gönder
        public async Task<List<UserSession>> GetActiveSessionsAsync()
        {
            var allSessions = _userSessions.Values.ToList();

            foreach (var session in allSessions)
            {
                _logger.LogInformation($"Session Debug - User: {session.Username}, IsActive: {session.IsActive}, IsPollingActive: {session.IsPollingActive}, PushToken: {(string.IsNullOrEmpty(session.PushToken) ? "NONE" : "EXISTS")}");
            }

            // YENI LOGIC: Push token varsa notification gönder
            var activeSessions = allSessions.Where(s =>
                (s.IsActive && s.IsPollingActive) || // Normal active sessions
                (!string.IsNullOrEmpty(s.PushToken)) // VEYA push token varsa
            ).ToList();

            _logger.LogInformation($"Total sessions: {allSessions.Count}, Active sessions (with push): {activeSessions.Count}");

            return activeSessions;
        }

        public async Task SetUserPollingStatusAsync(string username, bool isActive)
        {
            if (_userSessions.TryGetValue(username, out var session))
            {
                session.IsPollingActive = isActive;
                session.LastActivity = DateTime.Now;
                _logger.LogInformation($"Polling status updated for {username}: {isActive}");
                await SaveSessionsToFile();
            }
        }

        public async Task UpdateUserActivityAsync(string username)
        {
            if (_userSessions.TryGetValue(username, out var session))
            {
                session.LastActivity = DateTime.Now;
                await SaveSessionsToFile();
            }
        }

        // Push notification token kaydetme - IMPROVED
        public async Task RegisterDeviceAsync(string username, string pushToken, string deviceType, object? deviceInfo)
        {
            if (_userSessions.TryGetValue(username, out var session))
            {
                session.PushToken = pushToken;
                session.DeviceType = deviceType;
                session.DeviceInfo = deviceInfo;
                session.LastActivity = DateTime.Now;
                session.IsActive = true;
                session.IsPollingActive = true; // FORCE TRUE when registering push token

                _logger.LogInformation($"Push token registered for {username}: {pushToken.Substring(0, Math.Min(20, pushToken.Length))}... - POLLING FORCED ACTIVE");
                await SaveSessionsToFile();
            }
            else
            {
                var newSession = new UserSession
                {
                    Username = username,
                    ConnectionId = "MOBILE_DEVICE",
                    LoginTime = DateTime.Now,
                    LastActivity = DateTime.Now,
                    IsActive = true,
                    IsPollingActive = true, // CRITICAL: Always true for push notifications
                    PushToken = pushToken,
                    DeviceType = deviceType,
                    DeviceInfo = deviceInfo
                };

                _userSessions.AddOrUpdate(username, newSession, (key, existing) =>
                {
                    existing.PushToken = pushToken;
                    existing.DeviceType = deviceType;
                    existing.DeviceInfo = deviceInfo;
                    existing.LastActivity = DateTime.Now;
                    existing.IsActive = true;
                    existing.IsPollingActive = true; // FORCE ACTIVE
                    return existing;
                });

                _logger.LogInformation($"New mobile session created for {username} with push token - POLLING ACTIVE");
                await SaveSessionsToFile();
            }
        }

        public async Task<List<string>> GetUserPushTokensAsync(string username)
        {
            var tokens = new List<string>();

            if (_userSessions.TryGetValue(username, out var session) &&
                !string.IsNullOrEmpty(session.PushToken))
            {
                tokens.Add(session.PushToken);
            }

            return tokens;
        }

        // Heartbeat endpoint için - session'ı aktif tut
        public async Task UpdateLastSeenAsync(string username, DateTime timestamp)
        {
            if (_userSessions.TryGetValue(username, out var session))
            {
                session.LastActivity = timestamp;
                // Push token varsa polling'i aktif tut
                if (!string.IsNullOrEmpty(session.PushToken))
                {
                    session.IsPollingActive = true;
                }
                await SaveSessionsToFile();
                _logger.LogInformation($"Last seen updated for {username}: {timestamp}");
            }
        }

        public async Task CleanupInactiveSessionsAsync(TimeSpan inactivityThreshold)
        {
            var cutoffTime = DateTime.Now - inactivityThreshold;
            var inactiveSessions = _userSessions.Values
                .Where(s => s.LastActivity < cutoffTime && string.IsNullOrEmpty(s.PushToken)) // Push token yoksa temizle
                .ToList();

            foreach (var session in inactiveSessions)
            {
                session.IsActive = false;
                session.IsPollingActive = false;
                _logger.LogInformation($"Session marked inactive due to inactivity: {session.Username}");
            }

            await SaveSessionsToFile();
        }

        public async Task<int> GetActiveUserCountAsync()
        {
            // Push token varsa aktif say
            var count = _userSessions.Values.Count(s =>
                (s.IsActive && s.IsPollingActive) ||
                !string.IsNullOrEmpty(s.PushToken));
            return count;
        }
    }

    public class UserSession
    {
        public string Username { get; set; } = "";
        public string ConnectionId { get; set; } = "";
        public DateTime LoginTime { get; set; }
        public DateTime LastActivity { get; set; }
        public bool IsActive { get; set; } = true;
        public bool IsPollingActive { get; set; } = true;
        public string? LastError { get; set; }
        public int PollingErrorCount { get; set; } = 0;
        public string? PushToken { get; set; }
        public string? DeviceType { get; set; }
        public object? DeviceInfo { get; set; }
    }
}


//using DesingtechNotificationMobileAppService.Models;
//using System.Collections.Concurrent;
//using System.Text.Json;

//namespace DesingtechNotificationMobileAppService.Services
//{
//	public class UserSessionService
//	{
//		private readonly ConcurrentDictionary<string, UserSession> _userSessions = new();
//		private readonly ILogger<UserSessionService> _logger;
//        private readonly string _sessionFilePath;
//        public UserSessionService(ILogger<UserSessionService> logger)
//		{
//			_logger = logger;
//            var dataDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), "DesNotificationApi");
//            Directory.CreateDirectory(dataDir);
//            _sessionFilePath = Path.Combine(dataDir, "sessions.json");

//            // Başlangıçta session'ları yükle
//            LoadSessionsFromFile();
//        }




//		#region Session Settings


//		private void LoadSessionsFromFile()
//        {
//            try
//            {
//                if (File.Exists(_sessionFilePath))
//                {
//                    var json = File.ReadAllText(_sessionFilePath);
//                    var sessions = JsonSerializer.Deserialize<Dictionary<string, UserSession>>(json);
//                    if (sessions != null)
//                    {
//                        foreach (var kvp in sessions)
//                        {
//                            _userSessions.TryAdd(kvp.Key, kvp.Value);
//                        }
//                        _logger.LogInformation($"Loaded {sessions.Count} sessions from file");
//                    }
//                }
//            }
//            catch (Exception ex)
//            {
//                _logger.LogError(ex, "Error loading sessions from file");
//            }
//        }



//        private async Task SaveSessionsToFile()
//        {
//            try
//            {
//                var sessions = _userSessions.ToDictionary(kvp => kvp.Key, kvp => kvp.Value);
//                var json = JsonSerializer.Serialize(sessions, new JsonSerializerOptions { WriteIndented = true });
//                await File.WriteAllTextAsync(_sessionFilePath, json);
//            }
//            catch (Exception ex)
//            {
//                _logger.LogError(ex, "Error saving sessions to file");
//            }
//        }

//        #endregion


//        public async Task AddUserSessionAsync(string username, string connectionId)
//		{
//			var session = new UserSession
//			{
//				Username = username,
//				ConnectionId = connectionId,
//				LoginTime = DateTime.Now,
//				LastActivity = DateTime.Now,
//				IsActive = true,
//				IsPollingActive = true // Default olarak polling aktif
//			};

//			_userSessions.AddOrUpdate(username, session, (key, existing) =>
//			{
//				existing.ConnectionId = connectionId;
//				existing.LastActivity = DateTime.Now;
//				existing.IsActive = true;
//				return existing;
//			});

//			_logger.LogInformation($"User session added/updated: {username} -> {connectionId}");
//            await SaveSessionsToFile();
//            await Task.CompletedTask;
//		}

//		public async Task RemoveUserSessionAsync(string username, string connectionId)
//		{
//			if (_userSessions.TryGetValue(username, out var session) && session.ConnectionId == connectionId)
//			{
//				session.IsActive = false;
//				session.IsPollingActive = false;
//			}

//			_logger.LogInformation($"User session deactivated: {username}");
//			await Task.CompletedTask;
//		}

//		public async Task<UserSession?> GetUserSessionAsync(string username)
//		{
//			_userSessions.TryGetValue(username, out var session);
//			return await Task.FromResult(session);
//		}

//        public async Task<List<UserSession>> GetActiveSessionsAsync()
//        {
//            var allSessions = _userSessions.Values.ToList();

//            // DEBUG: Tüm session'ları logla
//            foreach (var session in allSessions)
//            {
//                _logger.LogInformation($"Session Debug - User: {session.Username}, IsActive: {session.IsActive}, IsPollingActive: {session.IsPollingActive}, PushToken: {(string.IsNullOrEmpty(session.PushToken) ? "NONE" : "EXISTS")}");
//            }

//            var activeSessions = allSessions.Where(s => s.IsActive && s.IsPollingActive).ToList();
//            _logger.LogInformation($"Total sessions: {allSessions.Count}, Active sessions: {activeSessions.Count}");

//            return await Task.FromResult(activeSessions);
//        }

//        public async Task SetUserPollingStatusAsync(string username, bool isActive)
//		{
//			if (_userSessions.TryGetValue(username, out var session))
//			{
//				session.IsPollingActive = isActive;
//				session.LastActivity = DateTime.Now;
//				_logger.LogInformation($"Polling status updated for {username}: {isActive}");
//			}
//			await Task.CompletedTask;
//		}

//		public async Task UpdateUserActivityAsync(string username)
//		{
//			if (_userSessions.TryGetValue(username, out var session))
//			{
//				session.LastActivity = DateTime.Now;
//			}
//			await Task.CompletedTask;
//		}

//		// Push notification token kaydetme
//		public async Task RegisterDeviceAsync(string username, string pushToken, string deviceType, object? deviceInfo)
//		{
//			if (_userSessions.TryGetValue(username, out var session))
//			{
//				session.PushToken = pushToken;
//				session.DeviceType = deviceType;
//				session.DeviceInfo = deviceInfo;
//				session.LastActivity = DateTime.Now;

//                session.IsActive = true;
//                session.IsPollingActive = true;

//                _logger.LogInformation($"Push token registered for {username}: {pushToken.Substring(0, Math.Min(20, pushToken.Length))}...");
//                await SaveSessionsToFile();
//            }
//			else
//			{
//				// Session yoksa yeni bir session oluştur
//				var newSession = new UserSession
//				{
//					Username = username,
//					ConnectionId = "MOBILE_DEVICE",
//					LoginTime = DateTime.Now,
//					LastActivity = DateTime.Now,
//					IsActive = true,
//					IsPollingActive = true,
//					PushToken = pushToken,
//					DeviceType = deviceType,
//					DeviceInfo = deviceInfo
//				};

//				_userSessions.AddOrUpdate(username, newSession, (key, existing) =>
//				{
//					existing.PushToken = pushToken;
//					existing.DeviceType = deviceType;
//					existing.DeviceInfo = deviceInfo;
//					existing.LastActivity = DateTime.Now;
//					return existing;
//				});

//				_logger.LogInformation($"New mobile session created for {username} with push token");
//			}

//			await Task.CompletedTask;
//		}

//		// Push notification gönderme için token'ları getir
//		public async Task<List<string>> GetUserPushTokensAsync(string username)
//		{
//			var tokens = new List<string>();

//			if (_userSessions.TryGetValue(username, out var session) &&
//				!string.IsNullOrEmpty(session.PushToken))
//			{
//				tokens.Add(session.PushToken);
//			}

//			return await Task.FromResult(tokens);
//		}

//		// Eski/inactive session'ları temizle
//		public async Task CleanupInactiveSessionsAsync(TimeSpan inactivityThreshold)
//		{
//			var cutoffTime = DateTime.Now - inactivityThreshold;
//			var inactiveSessions = _userSessions.Values
//				.Where(s => s.LastActivity < cutoffTime)
//				.ToList();

//			foreach (var session in inactiveSessions)
//			{
//				session.IsActive = false;
//				session.IsPollingActive = false;
//				_logger.LogInformation($"Session marked inactive due to inactivity: {session.Username}");
//			}

//			await Task.CompletedTask;
//		}

//		public async Task<int> GetActiveUserCountAsync()
//		{
//			var count = _userSessions.Values.Count(s => s.IsActive && s.IsPollingActive);
//			return await Task.FromResult(count);
//		}
//	}

//	// UserSession modelini genişlet
//	public class UserSession
//	{
//		public string Username { get; set; } = "";
//		public string ConnectionId { get; set; } = "";
//		public DateTime LoginTime { get; set; }
//		public DateTime LastActivity { get; set; }
//		public bool IsActive { get; set; } = true;
//		public bool IsPollingActive { get; set; } = true;
//		public string? LastError { get; set; }
//		public int PollingErrorCount { get; set; } = 0;

//		// Push notification için eklenen özellikler
//		public string? PushToken { get; set; }
//		public string? DeviceType { get; set; }
//		public object? DeviceInfo { get; set; }
//	}
//}

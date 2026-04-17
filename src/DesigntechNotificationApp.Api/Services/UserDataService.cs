using System.Text.Json;
using System.Security.Cryptography;
using System.Text;
using DesigntechNotificationApp.Shared.Models;

namespace DesigntechNotificationApp.Api.Services
{
	public class UserDataService
	{
		private readonly ILogger<UserDataService> _logger;
		private readonly string _baseDataPath;
		private readonly string _encryptionKey;

		public UserDataService(ILogger<UserDataService> logger, IConfiguration configuration)
		{
			_logger = logger;
			_baseDataPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), "DesNotificationMobileApi", "UserData");
			//_baseDataPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), "DesNotificationApi", "UserData");
			_encryptionKey = configuration.GetValue<string>("EncryptionKey") ?? "DefaultKey123456789012345678901234";

			// Base directory oluştur
			Directory.CreateDirectory(_baseDataPath);
		}

		public string GetUserDataDirectory(string username)
		{
			var userDir = Path.Combine(_baseDataPath, SanitizeUsername(username));
			Directory.CreateDirectory(userDir);
			return userDir;
		}

		public string GetUserDataFilePath(string username)
		{
			return Path.Combine(GetUserDataDirectory(username), "workitems.json");
		}

		public async Task<List<WindchillWorkItem>> GetUserLastWorkItemsAsync(string username)
		{
			try
			{
				var filePath = GetUserDataFilePath(username);
				if (!File.Exists(filePath))
				{
					return new List<WindchillWorkItem>();
				}

				var encryptedData = await File.ReadAllTextAsync(filePath);
				var jsonData = DecryptString(encryptedData, _encryptionKey);

				var userData = JsonSerializer.Deserialize<UserNotificationData>(jsonData);
				return userData?.LastWorkItems ?? new List<WindchillWorkItem>();
			}
			catch (Exception ex)
			{
				_logger.LogError(ex, $"Error reading user data for: {username}");
				return new List<WindchillWorkItem>();
			}
		}

		public async Task SaveUserWorkItemsAsync(string username, List<WindchillWorkItem> workItems)
		{
			try
			{
				var filePath = GetUserDataFilePath(username);

				var userData = new UserNotificationData
				{
					Username = username,
					LastWorkItems = workItems,
					LastCheck = DateTime.Now,
					DataFilePath = filePath
				};

				var jsonData = JsonSerializer.Serialize(userData, new JsonSerializerOptions
				{
					WriteIndented = true
				});

				var encryptedData = EncryptString(jsonData, _encryptionKey);
				await File.WriteAllTextAsync(filePath, encryptedData);

				_logger.LogInformation($"Saved {workItems.Count} work items for user: {username}");
			}
			catch (Exception ex)
			{
				_logger.LogError(ex, $"Error saving user data for: {username}");
			}
		}

		public async Task<NotificationMessage?> CompareAndGetChangesAsync(string username, List<WindchillWorkItem> newWorkItems)
		{
			try
			{
				var lastWorkItems = await GetUserLastWorkItemsAsync(username);

				// Yeni öğeleri bul (ID bazında karşılaştırma)
				var lastIds = lastWorkItems.Select(x => x.Id).ToHashSet();
				var newItems = newWorkItems.Where(x => !lastIds.Contains(x.Id)).ToList();

				// Güncellenmiş öğeleri bul (ID aynı ama diğer alanlar farklı)
				var updatedItems = new List<WindchillWorkItem>();
				foreach (var newItem in newWorkItems)
				{
					var lastItem = lastWorkItems.FirstOrDefault(x => x.Id == newItem.Id);
					if (lastItem != null && IsWorkItemUpdated(lastItem, newItem))
					{
						updatedItems.Add(newItem);
					}
				}

				// Değişiklik varsa notification message oluştur
				if (newItems.Any() || updatedItems.Any())
				{
					// Yeni veriyi kaydet
					await SaveUserWorkItemsAsync(username, newWorkItems);

					return new NotificationMessage
					{
						Type = newItems.Any() ? "NEW_WORKITEM" : "UPDATE_WORKITEM",
						NewItems = newItems,
						UpdatedItems = updatedItems,
						Timestamp = DateTime.Now,
						TotalCount = newWorkItems.Count
					};
				}

				return null; // Değişiklik yok
			}
			catch (Exception ex)
			{
				_logger.LogError(ex, $"Error comparing work items for user: {username}");
				return null;
			}
		}

		public async Task CleanupUserDataAsync(string username)
		{
			try
			{
				var userDir = GetUserDataDirectory(username);
				if (Directory.Exists(userDir))
				{
					Directory.Delete(userDir, true);
					_logger.LogInformation($"Cleaned up data for user: {username}");
				}
			}
			catch (Exception ex)
			{
				_logger.LogError(ex, $"Error cleaning up data for user: {username}");
			}
		}

		private bool IsWorkItemUpdated(WindchillWorkItem oldItem, WindchillWorkItem newItem)
		{
			return oldItem.State != newItem.State ||
				   oldItem.Priority != newItem.Priority ||
				   oldItem.TaskName != newItem.TaskName;
		}

		private string SanitizeUsername(string username)
		{
			// Kullanıcı adını dosya sistemi için güvenli hale getir
			var invalidChars = Path.GetInvalidFileNameChars();
			return string.Join("_", username.Split(invalidChars, StringSplitOptions.RemoveEmptyEntries));
		}

		private string EncryptString(string plainText, string key)
		{
			byte[] iv = new byte[16];
			using (Aes aes = Aes.Create())
			{
				byte[] keyBytes = Encoding.UTF8.GetBytes(key);
				if (keyBytes.Length != 16 && keyBytes.Length != 24 && keyBytes.Length != 32)
				{
					Array.Resize(ref keyBytes, 32);
				}

				aes.Key = keyBytes;
				aes.IV = iv;

				using (var memoryStream = new MemoryStream())
				{
					using (var cryptoStream = new CryptoStream(memoryStream, aes.CreateEncryptor(), CryptoStreamMode.Write))
					using (var streamWriter = new StreamWriter(cryptoStream))
					{
						streamWriter.Write(plainText);
					}
					return Convert.ToBase64String(memoryStream.ToArray());
				}
			}
		}

		private string DecryptString(string cipherText, string key)
		{
			byte[] iv = new byte[16];
			byte[] buffer = Convert.FromBase64String(cipherText);

			using (Aes aes = Aes.Create())
			{
				byte[] keyBytes = Encoding.UTF8.GetBytes(key);
				if (keyBytes.Length != 16 && keyBytes.Length != 24 && keyBytes.Length != 32)
				{
					Array.Resize(ref keyBytes, 32);
				}

				aes.Key = keyBytes;
				aes.IV = iv;

				using (MemoryStream memoryStream = new MemoryStream(buffer))
				using (CryptoStream cryptoStream = new CryptoStream(memoryStream, aes.CreateDecryptor(), CryptoStreamMode.Read))
				using (StreamReader streamReader = new StreamReader(cryptoStream))
				{
					return streamReader.ReadToEnd();
				}
			}
		}
	}
}
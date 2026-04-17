using DesigntechNotificationApp.Shared.Models; // Shared projesinden geldiğine dikkat et
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace DesigntechNotificationApp.Api.Services;

public class ConfigService
{
	private readonly string _configFilePath;
	private readonly string _encryptionKey;
	private readonly ILogger<ConfigService> _logger;

	public ConfigService(IConfiguration configuration, ILogger<ConfigService> logger)
	{
		_logger = logger;
		// Windows Service olarak da çalışacağı için CommonApplicationData en doğrusu
		var configDirectory = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), "DesigntechNotificationApi");
		Directory.CreateDirectory(configDirectory);

		_configFilePath = Path.Combine(configDirectory, "connections.json");
		_encryptionKey = configuration.GetValue<string>("EncryptionKey") ?? "DefaultKey123456789012345678901234";
	}

	public ConnectionConfig? GetConnectionConfig()
	{
		try
		{
			if (!File.Exists(_configFilePath))
				return null;

			var encryptedData = File.ReadAllText(_configFilePath);
			var jsonString = DecryptString(encryptedData, _encryptionKey);
			return JsonSerializer.Deserialize<ConnectionConfig>(jsonString);
		}
		catch (Exception ex)
		{
			_logger.LogError(ex, "Ayarlar dosyası okunurken hata oluştu.");
			return null;
		}
	}

	public WindchillConfig? GetWindchillConfig() => GetConnectionConfig()?.Windchill;

	public LdapConfig? GetLdapConfig() => GetConnectionConfig()?.Ldap;

	public PollingConfig GetPollingConfig() => GetConnectionConfig()?.Polling ?? new PollingConfig();

	public async Task<bool> SaveConnectionConfigAsync(ConnectionConfig config)
	{
		try
		{
			var jsonString = JsonSerializer.Serialize(config, new JsonSerializerOptions { WriteIndented = true });
			var encryptedData = EncryptString(jsonString, _encryptionKey);

			await File.WriteAllTextAsync(_configFilePath, encryptedData);
			_logger.LogInformation("Yeni bağlantı ayarları başarıyla şifrelenip kaydedildi.");
			return true;
		}
		catch (Exception ex)
		{
			_logger.LogError(ex, "Ayarlar kaydedilirken kritik bir hata oluştu.");
			return false;
		}
	}

	#region Encryption & Decryption Helpers
	private string EncryptString(string plainText, string key)
	{
		byte[] iv = new byte[16];
		using var aes = Aes.Create();

		byte[] keyBytes = Encoding.UTF8.GetBytes(key);
		if (keyBytes.Length != 16 && keyBytes.Length != 24 && keyBytes.Length != 32)
			Array.Resize(ref keyBytes, 32);

		aes.Key = keyBytes;
		aes.IV = iv;

		using var memoryStream = new MemoryStream();
		using var cryptoStream = new CryptoStream(memoryStream, aes.CreateEncryptor(), CryptoStreamMode.Write);
		using var streamWriter = new StreamWriter(cryptoStream);

		streamWriter.Write(plainText);
		streamWriter.Flush();
		cryptoStream.FlushFinalBlock();

		return Convert.ToBase64String(memoryStream.ToArray());
	}

	private string DecryptString(string cipherText, string key)
	{
		byte[] buffer = Convert.FromBase64String(cipherText);
		using var aes = Aes.Create();

		byte[] keyBytes = Encoding.UTF8.GetBytes(key);
		if (keyBytes.Length != 16 && keyBytes.Length != 24 && keyBytes.Length != 32)
			Array.Resize(ref keyBytes, 32);

		aes.Key = keyBytes;
		aes.IV = new byte[16];

		using var memoryStream = new MemoryStream(buffer);
		using var cryptoStream = new CryptoStream(memoryStream, aes.CreateDecryptor(), CryptoStreamMode.Read);
		using var streamReader = new StreamReader(cryptoStream);

		return streamReader.ReadToEnd();
	}
	#endregion
}
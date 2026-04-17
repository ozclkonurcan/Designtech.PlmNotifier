using DesigntechNotificationApp.Shared.Models;
using System.Net.Http.Headers;
using System.Net.Http.Json;


namespace DesigntechNotificationApp.Mobile.Services;

public class ApiService
{
	private readonly HttpClient _httpClient;

	public ApiService()
	{
		_httpClient = new HttpClient();
		_httpClient.Timeout = TimeSpan.FromSeconds(30);
	}

	// RN'deki Constants.expoConfig?.extra?.EXPO_PUBLIC_BASE_URL mantığı
	public async Task<string> GetBaseUrlAsync()
	{
		var savedUrl = await SecureStorage.Default.GetAsync("apiBaseUrl");
		// Eğer URL kaydedilmemişse varsayılan bir adres dön
		return string.IsNullOrEmpty(savedUrl) ? "https://localhost:7208" : savedUrl;
	}

	// Tablo 2: Güvenli İstek Atmak İçin Token Okuma
	public async Task<string?> GetTokenAsync()
	{
		return await SecureStorage.Default.GetAsync("authToken");
	}

	// RN'deki checkHealth fonksiyonunun karşılığı (Setup ekranı için)
	public async Task<bool> CheckHealthAsync(string? customUrl = null)
	{
		try
		{
			var baseUrl = customUrl ?? await GetBaseUrlAsync();
			var response = await _httpClient.GetAsync($"{baseUrl}/api/Connection/health");
			return response.IsSuccessStatusCode;
		}
		catch
		{
			return false;
		}
	}

	// RN'deki login fonksiyonunun karşılığı
	public async Task<LoginResponse> LoginAsync(string username, string password)
	{
		try
		{
			var baseUrl = await GetBaseUrlAsync();
			var request = new LoginRequest { Username = username, Password = password };

			// API'ye POST isteği at
			var response = await _httpClient.PostAsJsonAsync($"{baseUrl}/api/Auth/login", request);

			// Yanıtı JSON'dan nesneye çevir
			var result = await response.Content.ReadFromJsonAsync<LoginResponse>();

			// Başarılıysa ve token geldiyse güvenli kasaya (SecureStorage) kaydet
			if (result != null && result.Success && !string.IsNullOrEmpty(result.Token))
			{
				await SecureStorage.Default.SetAsync("authToken", result.Token);

				// İleride push token işlerini de buraya ekleyeceğiz
			}

			return result ?? new LoginResponse { Success = false, Message = "Sunucudan boş yanıt döndü." };
		}
		catch (Exception ex)
		{
			return new LoginResponse { Success = false, Message = $"Bağlantı hatası: {ex.Message}" };
		}
	}


	// RN'deki fetch(`${apiUrl}/api/Connection/save-config`) metodunun karşılığı
	public async Task<bool> SaveConfigurationAsync(SaveConfigRequest request)
	{
		try
		{
			var baseUrl = await GetBaseUrlAsync();
			var response = await _httpClient.PostAsJsonAsync($"{baseUrl}/api/Connection/save-config", request);
			return response.IsSuccessStatusCode;
		}
		catch
		{
			return false;
		}
	}

	// RN'deki fetch(`${apiUrl}/api/Connection/test-ldap`) karşılığı
	public async Task<(bool Success, string Message)> TestLdapConnectionAsync()
	{
		try
		{
			var baseUrl = await GetBaseUrlAsync();
			var response = await _httpClient.GetAsync($"{baseUrl}/api/Connection/test-ldap");
			var content = await response.Content.ReadAsStringAsync();

			return (response.IsSuccessStatusCode, content ?? (response.IsSuccessStatusCode ? "Bağlantı başarılı" : "Bağlantı başarısız"));
		}
		catch (Exception ex)
		{
			return (false, $"Hata: {ex.Message}");
		}
	}


	// İş emirlerini (WorkItems) getiren metod
	public async Task<WorkItemsResponse> GetWorkItemsAsync()
	{
		try
		{
			var baseUrl = await GetBaseUrlAsync();
			var token = await GetTokenAsync();

			if (string.IsNullOrEmpty(token))
				return new WorkItemsResponse { Success = false, Error = "Yetki token'ı bulunamadı." };

			_httpClient.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);

			var response = await _httpClient.GetAsync($"{baseUrl}/api/Notification/workitems");

			if (response.IsSuccessStatusCode)
			{
				// İŞTE BURASI ÇOK KRİTİK:
				// JSON'daki 'data' yı C#'taki 'Data' ya otomatik eşle diyoruz.
				var options = new System.Text.Json.JsonSerializerOptions
				{
					PropertyNameCaseInsensitive = true
				};

				var result = await response.Content.ReadFromJsonAsync<WorkItemsResponse>(options);
				return result ?? new WorkItemsResponse { Success = false, Error = "Veri boş döndü." };
			}

			return new WorkItemsResponse { Success = false, Error = $"Hata Kodu: {response.StatusCode}" };
		}
		catch (Exception ex)
		{
			return new WorkItemsResponse { Success = false, Error = $"Bağlantı Hatası: {ex.Message}" };
		}
	}
}
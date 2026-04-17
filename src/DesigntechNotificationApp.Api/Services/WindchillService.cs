using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using DesigntechNotificationApp.Api.Interfaces;
using DesigntechNotificationApp.Shared.Models;

namespace DesigntechNotificationApp.Api.Services;

public class WindchillService : IWindchillService
{
	private readonly HttpClient _httpClient;
	private readonly ConfigService _configService;
	private readonly ILogger<WindchillService> _logger;

	public WindchillService(HttpClient httpClient, ConfigService configService, ILogger<WindchillService> logger)
	{
		_httpClient = httpClient;
		_configService = configService;
		_logger = logger;
	}

	public async Task<List<WindchillWorkItem>> GetUserWorkItemsAsync(string username, string password)
	{
		try
		{
			var config = _configService.GetWindchillConfig();
			if (config == null || string.IsNullOrEmpty(config.BaseUrl))
				return new List<WindchillWorkItem>();

			_httpClient.Timeout = TimeSpan.FromSeconds(config.Timeout);
			var apiUrl = BuildApiUrl(config);

			var credentials = Convert.ToBase64String(Encoding.ASCII.GetBytes($"{username}:{password}"));
			var request = new HttpRequestMessage(HttpMethod.Get, apiUrl);
			request.Headers.Add("Authorization", $"Basic {credentials}");
			request.Headers.Add("Prefer", "odata.maxpagesize=50");

			if (!string.IsNullOrEmpty(config.CsrfNonce))
			{
				request.Headers.Add("CSRF_NONCE", config.CsrfNonce);
			}

			var response = await _httpClient.SendAsync(request);

			if (response.IsSuccessStatusCode)
			{
				var content = await response.Content.ReadAsStringAsync();

				// WindchillApiResponse ve WorkItem nesnelerinin Shared.Models içinde olduğunu varsayıyoruz (Eski projendeki WorkItemModels.cs içindekiler)
				var apiResponse = JsonSerializer.Deserialize<WindchillApiResponse>(content, new JsonSerializerOptions
				{
					PropertyNameCaseInsensitive = true
				});

				return apiResponse?.Value ?? new List<WindchillWorkItem>();
			}

			_logger.LogWarning($"Windchill API Hatası: {response.StatusCode}");
			return new List<WindchillWorkItem>();
		}
		catch (Exception ex)
		{
			_logger.LogError(ex, "Windchill bağlantı hatası.");
			return new List<WindchillWorkItem>();
		}
	}

	public async Task<bool> TestConnectionAsync(string username, string password)
	{
		try
		{
			// Eğer veri dönebiliyorsa (veya 0 tane gelse bile hata fırlatmıyorsa) bağlantı başarılıdır
			await GetUserWorkItemsAsync(username, password);
			return true;
		}
		catch
		{
			return false;
		}
	}

	private string BuildApiUrl(WindchillConfig config)
	{
		var baseUrl = config.BaseUrl.TrimEnd('/');
		var endpoint = config.WorkItemsEndpoint.TrimStart('/');
		return $"{baseUrl}/{endpoint}?$orderby=CreatedOn desc&$top={config.MaxResults}&$expand=Subject,Activity";
	}
}
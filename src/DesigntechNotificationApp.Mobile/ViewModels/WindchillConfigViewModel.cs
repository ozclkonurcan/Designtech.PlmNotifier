using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using DesigntechNotificationApp.Mobile.Services;
using DesigntechNotificationApp.Shared.Models;
using System.Buffers.Text;
using System.Text.Json;

namespace DesigntechNotificationApp.Mobile.ViewModels;

public partial class WindchillConfigViewModel : ObservableObject
{
	private readonly ApiService _apiService;

	public WindchillConfigViewModel(ApiService apiService)
	{
		_apiService = apiService;
		// Varsayılan değerler
		BaseUrl = "http://192.168.1.11";
		WorkItemsEndpoint = "/Windchill/servlet/odata/v5/Workflow/WorkItems";
		Timeout = "30";
		MaxResults = "50";
	}

	[ObservableProperty] private string _baseUrl;
	[ObservableProperty] private string _workItemsEndpoint;
	[ObservableProperty] private string _timeout;
	[ObservableProperty] private string _maxResults;
	[ObservableProperty] private string _csrfNonce = string.Empty;

	[ObservableProperty] private bool _isLoading;

	[RelayCommand]
	public async Task SaveConfigAndTestAsync()
	{
		if (string.IsNullOrWhiteSpace(BaseUrl))
		{
			await App.Current.MainPage.DisplayAlert("Hata", "Windchill Base URL zorunludur.", "Tamam");
			return;
		}

		IsLoading = true;
		try
		{
			// 1. Önceki ekrandan kaydedilen LDAP ayarlarını kasadan oku
			var ldapConfigJson = await SecureStorage.Default.GetAsync("ldapConfig");
			if (string.IsNullOrEmpty(ldapConfigJson))
			{
				await App.Current.MainPage.DisplayAlert("Hata", "LDAP ayarları bulunamadı. Lütfen bir önceki adıma dönün.", "Tamam");
				return;
			}

			var ldapConfig = JsonSerializer.Deserialize<LdapConfig>(ldapConfigJson);

			// 2. Windchill ayarlarını toparla
			var windchillConfig = new WindchillConfig
			{
				BaseUrl = BaseUrl,
				WorkItemsEndpoint = WorkItemsEndpoint,
				Timeout = int.TryParse(Timeout, out int t) ? t : 30,
				MaxResults = int.TryParse(MaxResults, out int m) ? m : 50,
				CsrfNonce = CsrfNonce
			};

			// 3. API'ye gidecek dev paketi hazırla
			var requestPayload = new SaveConfigRequest
			{
				Ldap = ldapConfig!,
				Windchill = windchillConfig,
				Polling = new PollingConfig
				{
					IntervalSeconds = 30,
					IsEnabled = true,
					MaxConcurrentUsers = 100
				}
			};

			// 4. API'ye gönder
			var isSuccess = await _apiService.SaveConfigurationAsync(requestPayload);

			if (isSuccess)
			{
				await App.Current.MainPage.DisplayAlert("Başarılı", "Tüm ayarlar API'ye kaydedildi.", "Test Et");

				// Son adım olan Test ekranına geçiş yap
				await Shell.Current.GoToAsync("TestConnectionsPage");
			}
			else
			{
				await App.Current.MainPage.DisplayAlert("Hata", "Ayarlar API'ye kaydedilemedi.", "Tamam");
			}
		}
		catch (Exception ex)
		{
			await App.Current.MainPage.DisplayAlert("Hata", $"Beklenmeyen bir sorun oluştu: {ex.Message}", "Tamam");
		}
		finally
		{
			IsLoading = false;
		}
	}

	[RelayCommand]
	public async Task CancelAsync()
	{
		var result = await App.Current.MainPage.DisplayAlert("İptal Et", "Ayarları iptal edip giriş ekranına dönmek istediğinize emin misiniz?", "Evet", "Hayır");
		if (result) await Shell.Current.GoToAsync("//LoginPage");
	}
}
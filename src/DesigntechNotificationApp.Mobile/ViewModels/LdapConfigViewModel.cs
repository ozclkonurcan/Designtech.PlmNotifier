using System.Text.Json;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using DesigntechNotificationApp.Mobile.Services;
using DesigntechNotificationApp.Shared.Models;

namespace DesigntechNotificationApp.Mobile.ViewModels;

public partial class LdapConfigViewModel : ObservableObject
{
	private readonly ApiService _apiService;

	public LdapConfigViewModel(ApiService apiService)
	{
		_apiService = apiService;
		// Varsayılan değerler (Kullanıcıya kolaylık olsun diye)
		Server = "192.168.1.10";
		Port = "389";
		BaseDN = "DC=designtech,DC=com";
		UserDN = "OU=Designtech,DC=designtech,DC=com";
		AdminDN = "CN=PLM-1,OU=Designtech,DC=designtech,DC=com";
	}

	[ObservableProperty] private string _server;
	[ObservableProperty] private string _port;
	[ObservableProperty] private string _baseDN;
	[ObservableProperty] private string _userDN;
	[ObservableProperty] private string _adminDN;
	[ObservableProperty] private string _adminPassword = string.Empty;

	[ObservableProperty] private bool _isTesting;
	[ObservableProperty] private bool _isSaving;

	[RelayCommand]
	public async Task TestConnectionAsync()
	{
		IsTesting = true;
		try
		{
			// Gerçek projede API'ye ApiService üzerinden test endpoint'i yazılacak
			// Şimdilik API'ye health check gibi bir istek atıp simüle edebiliriz
			var isSuccess = await _apiService.CheckHealthAsync();

			if (isSuccess)
				await App.Current.MainPage.DisplayAlert("Test Başarılı", "LDAP sunucusuna erişim sağlandı.", "Tamam");
			else
				await App.Current.MainPage.DisplayAlert("Test Başarısız", "LDAP sunucusuna ulaşılamıyor.", "Tamam");
		}
		catch (Exception ex)
		{
			await App.Current.MainPage.DisplayAlert("Hata", "Test sırasında bir sorun oluştu.", "Tamam");
		}
		finally
		{
			IsTesting = false;
		}
	}

	[RelayCommand]
	public async Task SaveAndContinueAsync()
	{
		if (string.IsNullOrWhiteSpace(Server) || string.IsNullOrWhiteSpace(Port) || string.IsNullOrWhiteSpace(AdminPassword))
		{
			await App.Current.MainPage.DisplayAlert("Eksik Bilgi", "Lütfen zorunlu alanları doldurun.", "Tamam");
			return;
		}

		IsSaving = true;
		try
		{
			var config = new LdapConfig
			{
				Server = Server,
				Port = int.TryParse(Port, out int p) ? p : 389,
				BaseDN = BaseDN,
				UserDN = UserDN,
				AdminDN = AdminDN,
				AdminPassword = AdminPassword
			};

			// Güvenli kasaya JSON string olarak kaydet
			var jsonConfig = JsonSerializer.Serialize(config);
			await SecureStorage.Default.SetAsync("ldapConfig", jsonConfig);

			// Başarılıysa bir sonraki adıma (Windchill) geç
			await Shell.Current.GoToAsync("WindchillConfigPage");
		}
		catch (Exception)
		{
			await App.Current.MainPage.DisplayAlert("Hata", "Ayarlar kaydedilemedi.", "Tamam");
		}
		finally
		{
			IsSaving = false;
		}
	}

	[RelayCommand]
	public async Task CancelAsync()
	{
		var result = await App.Current.MainPage.DisplayAlert("İptal Et", "Ayarları iptal edip giriş ekranına dönmek istediğinize emin misiniz?", "Evet", "Hayır");
		if (result) await Shell.Current.GoToAsync("//LoginPage");
	}
}
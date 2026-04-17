using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using DesigntechNotificationApp.Mobile.Services;

namespace DesigntechNotificationApp.Mobile.ViewModels;

public partial class TestConnectionsViewModel : ObservableObject
{
	private readonly ApiService _apiService;

	public TestConnectionsViewModel(ApiService apiService)
	{
		_apiService = apiService;
	}

	// Durumlar: 0 = Bekliyor, 1 = Başarılı, 2 = Hatalı
	[ObservableProperty] private int _ldapStatus = 0;
	[ObservableProperty] private string _ldapMessage = "Test bekleniyor...";

	[ObservableProperty] private int _apiStatus = 0;
	[ObservableProperty] private string _apiMessage = "Test bekleniyor...";

	[ObservableProperty] private bool _isTestingAll;

	[RelayCommand]
	public async Task TestAllAsync()
	{
		IsTestingAll = true;

		// 1. API Testi
		ApiMessage = "Test ediliyor...";
		ApiStatus = 0;
		var apiResult = await _apiService.CheckHealthAsync();
		ApiStatus = apiResult ? 1 : 2;
		ApiMessage = apiResult ? "API bağlantısı başarılı." : "API'ye ulaşılamıyor.";

		// 2. LDAP Testi (API üzerinden)
		LdapMessage = "Test ediliyor...";
		LdapStatus = 0;
		var ldapResult = await _apiService.TestLdapConnectionAsync();
		LdapStatus = ldapResult.Success ? 1 : 2;
		LdapMessage = ldapResult.Message;

		IsTestingAll = false;
	}

	[RelayCommand]
	public async Task CompleteSetupAsync()
	{
		try
		{
			if (LdapStatus == 1 && ApiStatus == 1)
			{
				await App.Current.MainPage.DisplayAlert("Tebrikler", "Kurulum başarıyla tamamlandı. Giriş yapabilirsiniz.", "Tamam");

				// DİKKAT: Eğer hata buradaysa LoginPage bulunamadı demektir
				await Shell.Current.GoToAsync("LoginPage");
			}
			else
			{
				var result = await App.Current.MainPage.DisplayAlert("Bağlantı Hatası", "Bazı testler başarısız oldu. Yine de devam etmek istiyor musunuz?", "Evet", "Hayır");
				if (result)
				{
					await Shell.Current.GoToAsync("LoginPage");
				}
			}
		}
		catch (Exception ex)
		{
			// İşte burası bizim "kara kutumuz". Hata olursa patlamak yerine buraya düşecek.
			string errorLog = $"Hata: {ex.Message}\n\n";
			if (ex.InnerException != null)
				errorLog += $"Detay: {ex.InnerException.Message}";

			await App.Current.MainPage.DisplayAlert("NAVİGASYON HATASI", errorLog, "Tamam");
		}
	}
}
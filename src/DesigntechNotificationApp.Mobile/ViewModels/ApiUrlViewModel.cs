using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using DesigntechNotificationApp.Mobile.Services;

namespace DesigntechNotificationApp.Mobile.ViewModels;

public partial class ApiUrlViewModel : ObservableObject
{
	private readonly ApiService _apiService;

	public ApiUrlViewModel(ApiService apiService)
	{
		_apiService = apiService;
	}

	[ObservableProperty]
	private string _apiUrl = string.Empty;

	[ObservableProperty]
	private bool _isBusy;

	[ObservableProperty]
	private string _errorMessage = string.Empty;

	[RelayCommand]
	public async Task TestAndSaveAsync()
	{
		if (string.IsNullOrWhiteSpace(ApiUrl))
		{
			await App.Current.MainPage.DisplayAlert("Hata", "Lütfen API URL giriniz.", "Tamam");
			return;
		}

		IsBusy = true;
		ErrorMessage = string.Empty;

		try
		{
			// URL'in sonundaki slash'ı temizle (RN'deki replace mantığı)
			var cleanUrl = ApiUrl.TrimEnd('/');

			// RN'deki fetch(`${cleanUrl}/api/Connection/health`) işlemi
			var isSuccess = await _apiService.CheckHealthAsync(cleanUrl);

			if (isSuccess)
			{
				// Başarılıysa donanım kasasına kaydet
				await SecureStorage.Default.SetAsync("apiBaseUrl", cleanUrl);

				await App.Current.MainPage.DisplayAlert("Başarılı", "API bağlantısı başarılı!", "Devam Et");

				// Bir sonraki ekran olan LDAP ayarları sayfasına geçiş
				await Shell.Current.GoToAsync("LdapConfigPage");
			}
			else
			{
				ErrorMessage = "API bağlantısı başarısız. Lütfen adresi kontrol edin.";
			}
		}
		catch (Exception ex)
		{
			ErrorMessage = $"Bağlantı hatası: {ex.Message}";
		}
		finally
		{
			IsBusy = false;
		}
	}

	[RelayCommand]
	public async Task CancelAsync()
	{
		var result = await App.Current.MainPage.DisplayAlert("İptal Et", "Ayarları iptal edip giriş ekranına dönmek istediğinize emin misiniz?", "Evet, İptal Et", "Hayır");

		if (result)
		{
			// İptal edilirse Login ekranına (ana rota) geri dön
			await Shell.Current.GoToAsync("//LoginPage");
		}
	}
}
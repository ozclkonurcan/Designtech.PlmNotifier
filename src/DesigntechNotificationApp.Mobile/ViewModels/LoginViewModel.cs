using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using DesigntechNotificationApp.Mobile.Services;

namespace DesigntechNotificationApp.Mobile.ViewModels;

// Partial class olmak ZORUNDADIR (CommunityToolkit arka planda kod üretir)
public partial class LoginViewModel : ObservableObject
{
	private readonly ApiService _apiService;

	public LoginViewModel(ApiService apiService)
	{
		_apiService = apiService;
	}

	// [ObservableProperty] yazdığımızda UI bu değişkeni otomatik takip eder.
	// RN'deki const [username, setUsername] = useState(""); mantığıdır.
	[ObservableProperty]
	private string _username = string.Empty;

	[ObservableProperty]
	private string _password = string.Empty;

	[ObservableProperty]
	private string _errorMessage = string.Empty;

	[ObservableProperty]
	private bool _isBusy; // RN'deki isLoading state'i

	// Butona tıklandığında çalışacak olan Command
	[RelayCommand]
	public async Task LoginAsync()
	{
		if (string.IsNullOrWhiteSpace(Username) || string.IsNullOrWhiteSpace(Password))
		{
			ErrorMessage = "Lütfen tüm alanları doldurun.";
			return;
		}

		ErrorMessage = string.Empty;
		IsBusy = true; // UI'daki butonu disable et ve loading spinner'ı göster

		try
		{
			var result = await _apiService.LoginAsync(Username, Password);

			if (result.Success)
			{
				// Giriş Başarılı! Ana sayfaya (Tab bar'a) yönlendir.
				// (Ana sayfayı oluşturunca buranın yönlendirmesini aktif edeceğiz)
				// await Shell.Current.GoToAsync("//MainPage"); 
				// Login Başarılıysa
				//await Shell.Current.GoToAsync("//WorkItemsPage"); // Bu şekilde yapabilirsin
				await Shell.Current.GoToAsync("//WorkItemsPage");
				ErrorMessage = "Giriş Başarılı! (Yönlendirme eklenecek)";
			}
			else
			{
				ErrorMessage = result.Message ?? "Giriş başarısız.";
			}
		}
		catch (Exception ex)
		{
			ErrorMessage = $"Beklenmeyen hata: {ex.Message}";
		}
		finally
		{
			IsBusy = false; // İşlem bitti, loading'i kapat
		}
	}
}
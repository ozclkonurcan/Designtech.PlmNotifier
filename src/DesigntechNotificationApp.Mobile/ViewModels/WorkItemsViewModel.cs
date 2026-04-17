using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using DesigntechNotificationApp.Mobile.Services;
using DesigntechNotificationApp.Shared.Models;
using Microsoft.Maui.Networking; // Connectivity için

namespace DesigntechNotificationApp.Mobile.ViewModels;

public partial class WorkItemsViewModel : ObservableObject
{
	private readonly SignalRService _signalRService;
	private readonly ApiService _apiService;

	[ObservableProperty]
	private bool _isOffline;

	[ObservableProperty]
	private ObservableCollection<WorkItemDto> _workItems = new();

	[ObservableProperty] private bool _isRefreshing;
	[ObservableProperty] private bool _isLoading;
	[ObservableProperty] private string _userName = "Kullanıcı";

	// 💡 İKİ CONSTRUCTOR'I TEK BİR YERDE BİRLEŞTİRDİK
	public WorkItemsViewModel(ApiService apiService, SignalRService signalRService)
	{
		_apiService = apiService;
		_signalRService = signalRService;

		// 1. İlk açılışta internet var mı kontrol et
		IsOffline = Connectivity.Current.NetworkAccess != NetworkAccess.Internet;

		// 2. İnternet gidip geldiğinde anında haberdar olmak için dinleyici ekle
		Connectivity.Current.ConnectivityChanged += OnConnectivityChanged;

		// 3. SignalR'dan tetik gelince LoadDataCommand'ı çalıştır (Fışş Anı)
		_signalRService.OnWorkItemsUpdated += async () =>
		{
			MainThread.BeginInvokeOnMainThread(async () =>
			{
				await LoadDataAsync();
			});
		};
	}

	// İnternet değiştiğinde tetiklenecek metot:
	private void OnConnectivityChanged(object? sender, ConnectivityChangedEventArgs e)
	{
		IsOffline = e.NetworkAccess != NetworkAccess.Internet;

		// İnternet geri geldiyse listeyi otomatik yenile
		if (!IsOffline)
		{
			MainThread.BeginInvokeOnMainThread(() =>
			{
				LoadDataCommand.Execute(null);
			});
		}
	}

	[RelayCommand]
	public async Task LoadDataAsync()
	{
		if (IsLoading) return;

		IsLoading = true;
		IsRefreshing = true;

		try
		{
			var result = await _apiService.GetWorkItemsAsync();

			if (result.Success)
			{
				MainThread.BeginInvokeOnMainThread(() =>
				{
					WorkItems.Clear();
					if (result.Data != null)
					{
						foreach (var item in result.Data)
						{
							WorkItems.Add(item);
						}
					}

					if (!string.IsNullOrEmpty(result.Username))
						UserName = result.Username;
				});
			}
			else
			{
				MainThread.BeginInvokeOnMainThread(async () =>
				{
					await App.Current.MainPage.DisplayAlert("Hata", result.Error, "Tamam");
				});
			}
		}
		catch (Exception ex)
		{
			System.Diagnostics.Debug.WriteLine($"Veri çekme hatası: {ex.Message}");
		}
		finally
		{
			IsRefreshing = false;
			IsLoading = false;
		}
	}

	[RelayCommand]
	public async Task OpenSettingsAsync()
	{
		await Shell.Current.GoToAsync("ApiUrlPage");
	}

	[RelayCommand]
	public async Task InitializeAsync()
	{
		await LoadDataAsync();
		await _signalRService.ConnectAsync();
	}

	[RelayCommand]
	public async Task LogoutAsync()
	{
		bool confirm = await App.Current.MainPage.DisplayAlert("Çıkış", "Çıkış yapmak istediğinize emin misiniz?", "Evet", "Hayır");
		if (confirm)
		{
			await _signalRService.DisconnectAsync();
			SecureStorage.Default.Remove("authToken");
			await Shell.Current.GoToAsync("LoginPage");
		}
	}
}
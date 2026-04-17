using DesigntechNotificationApp.Shared.Models; // Modelimizi tanıması için ekledik
using Microsoft.AspNetCore.SignalR.Client;
using Plugin.LocalNotification;
using Plugin.LocalNotification.Core.Models;

namespace DesigntechNotificationApp.Mobile.Services;

public class SignalRService
{
	private HubConnection _hubConnection;
	private readonly ApiService _apiService;

	public event Action OnWorkItemsUpdated; // Veri güncellendiğinde ViewModel'i uyarmak için

	public SignalRService(ApiService apiService)
	{
		_apiService = apiService;
	}

	public async Task ConnectAsync()
	{
		// Zaten bağlıysa tekrar bağlanmaya çalışma
		if (_hubConnection?.State == HubConnectionState.Connected) return;

		var baseUrl = await _apiService.GetBaseUrlAsync();
		var token = await _apiService.GetTokenAsync();

		_hubConnection = new HubConnectionBuilder()
			.WithUrl($"{baseUrl}/notificationHub", options =>
			{
				options.AccessTokenProvider = () => Task.FromResult(token);
			})
			.WithAutomaticReconnect() // Bağlantı koparsa kendi kendine denesin
			.Build();

		_hubConnection.On<NotificationMessage>("WorkItemsUpdated", (notification) =>
		{
			System.Diagnostics.Debug.WriteLine("🔔 SignalR TETİKLENDİ! Veri geldi.");

			// Bildirimi Ana (UI) İş Parçacığına gönderiyoruz (HAYAT KURTARAN KISIM)
			MainThread.BeginInvokeOnMainThread(async () =>
			{
				try
				{
					// Windows'tan bildirim izni isteyelim (ilk seferde sorabilir)
					if (await LocalNotificationCenter.Current.AreNotificationsEnabled() == false)
					{
						await LocalNotificationCenter.Current.RequestNotificationPermission();
					}

					var request = new NotificationRequest
					{
						NotificationId = new Random().Next(1000, 9999),
						Title = "Windchill Bildirimi 🚀",
						Description = "İş emirlerinizde değişiklik var!",
						BadgeNumber = 1,
						Schedule = new NotificationRequestSchedule
						{
							NotifyTime = DateTime.Now
						}
					};

					System.Diagnostics.Debug.WriteLine("🚀 Ekrana Windows Toast Gönderiliyor...");
					await LocalNotificationCenter.Current.Show(request);
				}
				catch (Exception ex)
				{
					System.Diagnostics.Debug.WriteLine($"❌ Bildirim Gösterme Hatası: {ex.Message}");
				}
			});

			OnWorkItemsUpdated?.Invoke(); // Listeyi yenilemesi için ekranı tetikle
		});

		// KAPANMA LOGLARI BURADA OLMALI
		_hubConnection.Closed += (error) => {
			System.Diagnostics.Debug.WriteLine("❌ SignalR Bağlantısı Beklenmedik Şekilde Kapandı!");
			return Task.CompletedTask;
		};

		try
		{
			// BAĞLANMA İŞLEMİ
			await _hubConnection.StartAsync();
			System.Diagnostics.Debug.WriteLine("✅ SignalR Bağlantısı KURULDU!");
		}
		catch (Exception ex)
		{
			System.Diagnostics.Debug.WriteLine($"❌ SignalR Başlatma Hatası: {ex.Message}");
		}
	}

	public async Task DisconnectAsync()
	{
		// ÇIKIŞ YAPILDIĞINDA GERÇEKTEN BAĞLANTIYI KOPARAN KISIM BURASI
		if (_hubConnection != null)
		{
			await _hubConnection.StopAsync();
			await _hubConnection.DisposeAsync();
			System.Diagnostics.Debug.WriteLine("🛑 SignalR Bağlantısı Güvenli Bir Şekilde Kapatıldı.");
		}
	}
}
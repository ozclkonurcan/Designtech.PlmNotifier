using Microsoft.Extensions.Logging;
using Plugin.LocalNotification;

namespace DesigntechNotificationApp.Mobile
{
	public static class MauiProgram
	{
		public static MauiApp CreateMauiApp()
		{
			var builder = MauiApp.CreateBuilder();
			builder
				.UseMauiApp<App>()
				.UseLocalNotification()
				.ConfigureFonts(fonts =>
				{
					fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
					fonts.AddFont("OpenSans-Semibold.ttf", "OpenSansSemibold");
				});

#if DEBUG
			builder.Logging.AddDebug();
#endif

			// Servislerimizi sisteme kaydediyoruz
			builder.Services.AddSingleton<Services.ApiService>();
			builder.Services.AddSingleton<Services.SignalRService>();

			// View ve ViewModel kayıtları
			builder.Services.AddTransient<ViewModels.LoginViewModel>();
			builder.Services.AddTransient<Views.LoginPage>();
			builder.Services.AddTransient<ViewModels.ApiUrlViewModel>();
			builder.Services.AddTransient<Views.ApiUrlPage>();
			builder.Services.AddTransient<ViewModels.LdapConfigViewModel>();
			builder.Services.AddTransient<Views.LdapConfigPage>();
			builder.Services.AddTransient<ViewModels.WindchillConfigViewModel>();
			builder.Services.AddTransient<Views.WindchillConfigPage>();
			builder.Services.AddTransient<ViewModels.TestConnectionsViewModel>();
			builder.Services.AddTransient<Views.TestConnectionsPage>();
			builder.Services.AddTransient<ViewModels.WorkItemsViewModel>();
			builder.Services.AddTransient<Views.WorkItemsPage>();
			return builder.Build();
		}
	}
}

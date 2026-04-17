using Microsoft.Extensions.DependencyInjection;

namespace DesigntechNotificationApp.Mobile
{
	public partial class App : Application
	{
		public App()
		{
			InitializeComponent();
			// Burası 'new AppShell()' olmalı. 
			// Eğer 'new LoginPage()' falan yazıyorsa navigasyon sistemi (Shell) devre dışı kalır.
			MainPage = new AppShell();
		}

		//protected override Window CreateWindow(IActivationState? activationState)
		//{
		//	return new Window(new AppShell());
		//}
	}
}
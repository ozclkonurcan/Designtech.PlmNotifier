using DesigntechNotificationApp.Mobile.Views;

namespace DesigntechNotificationApp.Mobile
{
	public partial class AppShell : Shell
	{
		public AppShell()
		{
			InitializeComponent();


			// Sihirbaz sayfalarının yönlendirme (expo-router) kayıtları
			Routing.RegisterRoute("LoginPage", typeof(Views.LoginPage));
			Routing.RegisterRoute("WorkItemsPage", typeof(Views.WorkItemsPage));
			Routing.RegisterRoute("ApiUrlPage", typeof(ApiUrlPage));
			Routing.RegisterRoute("LdapConfigPage", typeof(LdapConfigPage)); // Bunu birazdan yapacağız
			Routing.RegisterRoute("WindchillConfigPage", typeof(WindchillConfigPage));
			Routing.RegisterRoute("TestConnectionsPage", typeof(TestConnectionsPage));
		}
	}
}

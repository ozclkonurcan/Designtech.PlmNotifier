using DesigntechNotificationApp.Mobile.ViewModels;

namespace DesigntechNotificationApp.Mobile.Views;

public partial class TestConnectionsPage : ContentPage
{
	// Beyni (ViewModel'ı) buraya enjekte ediyoruz
	public TestConnectionsPage(TestConnectionsViewModel viewModel)
	{
		InitializeComponent();

		// Ekranın verilerini ViewModel'a bağlıyoruz
		BindingContext = viewModel;
	}
}
using DesigntechNotificationApp.Mobile.ViewModels;

namespace DesigntechNotificationApp.Mobile.Views;

public partial class LoginPage : ContentPage
{
	public LoginPage(LoginViewModel viewModel)
	{
		InitializeComponent();

		// Ekranın bağlamını (State'ini) bizim yazdığımız ViewModel'a eşitliyoruz.
		BindingContext = viewModel;
	}
}
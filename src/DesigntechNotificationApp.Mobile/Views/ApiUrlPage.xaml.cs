using DesigntechNotificationApp.Mobile.ViewModels;

namespace DesigntechNotificationApp.Mobile.Views;

public partial class ApiUrlPage : ContentPage
{
	public ApiUrlPage(ApiUrlViewModel viewModel)
	{
		InitializeComponent();
		BindingContext = viewModel;
	}
}
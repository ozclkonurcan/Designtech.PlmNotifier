using DesigntechNotificationApp.Mobile.ViewModels;

namespace DesigntechNotificationApp.Mobile.Views;

public partial class WindchillConfigPage : ContentPage
{
	public WindchillConfigPage(WindchillConfigViewModel viewModel)
	{
		InitializeComponent();
		BindingContext = viewModel;
	}
}
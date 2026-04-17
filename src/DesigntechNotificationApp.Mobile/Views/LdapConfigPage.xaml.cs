using DesigntechNotificationApp.Mobile.ViewModels;

namespace DesigntechNotificationApp.Mobile.Views;

public partial class LdapConfigPage : ContentPage
{
	public LdapConfigPage(LdapConfigViewModel viewModel)
	{
		InitializeComponent();
		BindingContext = viewModel;
	}
}
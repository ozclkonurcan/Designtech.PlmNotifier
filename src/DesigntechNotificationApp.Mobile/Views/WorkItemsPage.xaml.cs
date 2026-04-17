using DesigntechNotificationApp.Mobile.ViewModels;

namespace DesigntechNotificationApp.Mobile.Views;

public partial class WorkItemsPage : ContentPage
{
	private readonly WorkItemsViewModel _viewModel;

	public WorkItemsPage(WorkItemsViewModel viewModel)
	{
		InitializeComponent();
		_viewModel = viewModel;
		BindingContext = _viewModel;
	}

	// Sayfa ekranda her göründüğünde verileri çek
	protected override void OnAppearing()
	{
		base.OnAppearing();

		// Sayfa her ekrana geldiğinde Init komutunu çalıştır
		_viewModel.InitializeCommand.Execute(null);
	}
}
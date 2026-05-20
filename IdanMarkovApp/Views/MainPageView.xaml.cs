using IdanMarkovApp.ViewModels;

namespace IdanMarkovApp.Views;

public partial class MainPageView : ContentPage
{
	public MainPageView(MainPageViewModel vm)
	{
		InitializeComponent();
		BindingContext = vm;
	}

	protected override async void OnAppearing()
	{
		base.OnAppearing();
		if (BindingContext is MainPageViewModel vm)
			await vm.LoadHobbiesAsync();
	}
}
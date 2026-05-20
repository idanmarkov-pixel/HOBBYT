using IdanMarkovApp.ViewModels;

namespace IdanMarkovApp.Views;

public partial class AdminView : ContentPage
{
    public AdminView(AdminViewModel vm)
    {
        InitializeComponent();
        BindingContext = vm;
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        (BindingContext as AdminViewModel)?.OnAppearing();
    }
}
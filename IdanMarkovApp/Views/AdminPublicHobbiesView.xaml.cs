using IdanMarkovApp.ViewModels;

namespace IdanMarkovApp.Views;

public partial class AdminPublicHobbiesView : ContentPage
{
    public AdminPublicHobbiesView(AdminPublicHobbiesViewModel vm)
    {
        InitializeComponent();
        BindingContext = vm;
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        (BindingContext as AdminPublicHobbiesViewModel)?.OnAppearing();
    }
}

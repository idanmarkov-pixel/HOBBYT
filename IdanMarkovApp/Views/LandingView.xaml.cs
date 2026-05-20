using IdanMarkovApp.ViewModels;

namespace IdanMarkovApp.Views;

public partial class LandingView : ContentPage
{
    public LandingView(LandingViewModel vm)
    {
        InitializeComponent();
        vm.Navigation = this.Navigation;
        BindingContext = vm;
    }
}

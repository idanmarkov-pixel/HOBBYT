using IdanMarkovApp.ViewModels;

namespace IdanMarkovApp.Views
{
    public partial class OnboardingView : ContentPage
    {
        public OnboardingView(OnboardingViewModel vm)
        {
            InitializeComponent();
            BindingContext = vm;
        }
    }
}

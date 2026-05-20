using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using IdanMarkovApp.Views;

namespace IdanMarkovApp.ViewModels
{
    public partial class LandingViewModel : ObservableObject
    {
        private readonly SignInView _signInView;
        private readonly SignUpView _signUpView;

        public INavigation? Navigation { get; set; }

        public LandingViewModel(SignInView signInView, SignUpView signUpView)
        {
            _signInView = signInView;
            _signUpView = signUpView;
        }

        [RelayCommand]
        private async Task GoToSignIn()
        {
            await Navigation!.PushAsync(_signInView);
        }

        [RelayCommand]
        private async Task GoToSignUp()
        {
            await Navigation!.PushAsync(_signUpView);
        }
    }
}

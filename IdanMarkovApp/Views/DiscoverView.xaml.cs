using IdanMarkovApp.ViewModels;

namespace IdanMarkovApp.Views
{
    public partial class DiscoverView : ContentPage
    {
        public DiscoverView(DiscoverViewModel vm)
        {
            InitializeComponent();
            BindingContext = vm;
        }

        protected override async void OnAppearing()
        {
            base.OnAppearing();
            if (BindingContext is DiscoverViewModel vm)
                await vm.LoadAsync();
        }
    }
}

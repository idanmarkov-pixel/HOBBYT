using IdanMarkovApp.ViewModels;

namespace IdanMarkovApp.Views
{
    public partial class ArchivedHobbiesView : ContentPage
    {
        private readonly ArchivedHobbiesViewModel _vm;

        public ArchivedHobbiesView(ArchivedHobbiesViewModel vm)
        {
            InitializeComponent();
            BindingContext = _vm = vm;
        }

        protected override async void OnAppearing()
        {
            base.OnAppearing();
            await _vm.LoadAsync();
        }
    }
}

using IdanMarkovApp.ViewModels;

namespace IdanMarkovApp.Views
{
    public partial class SessionHistoryView : ContentPage
    {
        private readonly SessionHistoryViewModel _vm;

        public SessionHistoryView(SessionHistoryViewModel vm)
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

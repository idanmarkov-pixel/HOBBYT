using IdanMarkovApp.ViewModels;

namespace IdanMarkovApp.Views
{
    public partial class CreateHobbyView : ContentPage
    {
        public CreateHobbyView(CreateHobbyViewModel vm)
        {
            InitializeComponent();
            BindingContext = vm;
        }
    }
}

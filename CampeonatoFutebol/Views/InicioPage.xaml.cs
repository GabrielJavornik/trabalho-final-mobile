using System.Windows.Input;

namespace CampeonatoFutebol.Views;

public partial class InicioPage : ContentPage
{
    public ICommand AbrirCampeonatos { get; }

    public InicioPage(Func<CampeonatosPage> criarCampeonatos)
    {
        InitializeComponent();
        AbrirCampeonatos = new Command(async () =>
        {
            if (Navigation.NavigationStack.LastOrDefault() == this)
                await Navigation.PushAsync(criarCampeonatos());
        });
        BindingContext = this;
    }
}

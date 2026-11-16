using CampeonatoFutebol.Core.Data;
using CampeonatoFutebol.UI;
using CampeonatoFutebol.ViewModels;

namespace CampeonatoFutebol.Views;

public partial class CampeonatosPage : ContentPage
{
    private readonly CampeonatosViewModel modelo;

    public CampeonatosPage(CampeonatoRepositorio repositorio, IToastService toast)
    {
        InitializeComponent();
        modelo = new CampeonatosViewModel(this, repositorio, toast, EncerrarEntradaAsync);
        BindingContext = modelo;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await modelo.CarregarAsync();
    }

    private async Task EncerrarEntradaAsync()
    {
        await CampoNovoCampeonato.HideSoftInputAsync(CancellationToken.None);
        CampoNovoCampeonato.Unfocus();
    }
}

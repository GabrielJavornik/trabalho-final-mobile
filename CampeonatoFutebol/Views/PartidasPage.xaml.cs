using CampeonatoFutebol.Core.Data;
using CampeonatoFutebol.UI;
using CampeonatoFutebol.ViewModels;

namespace CampeonatoFutebol.Views;

public partial class PartidasPage : ContentPage
{
    private readonly PartidasViewModel modelo;

    public PartidasPage(int campeonatoId, CampeonatoRepositorio repositorio, IToastService toast)
    {
        InitializeComponent();
        modelo = new PartidasViewModel(this, campeonatoId, repositorio, toast);
        BindingContext = modelo;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await modelo.CarregarAsync();
    }
}

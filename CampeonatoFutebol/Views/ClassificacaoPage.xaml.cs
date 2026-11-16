using CampeonatoFutebol.Core.Data;
using CampeonatoFutebol.ViewModels;

namespace CampeonatoFutebol.Views;

public partial class ClassificacaoPage : ContentPage
{
    private readonly ClassificacaoViewModel modelo;

    public ClassificacaoPage(int campeonatoId, CampeonatoRepositorio repositorio)
    {
        InitializeComponent();
        modelo = new ClassificacaoViewModel(this, campeonatoId, repositorio);
        BindingContext = modelo;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await modelo.CarregarAsync();
    }
}

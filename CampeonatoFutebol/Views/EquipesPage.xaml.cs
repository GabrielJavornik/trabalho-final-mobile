using CampeonatoFutebol.Core.Data;
using CampeonatoFutebol.UI;
using CampeonatoFutebol.ViewModels;

namespace CampeonatoFutebol.Views;

public partial class EquipesPage : ContentPage
{
    private readonly EquipesViewModel modelo;

    public EquipesPage(int campeonatoId, CampeonatoRepositorio repositorio, IToastService toast)
    {
        InitializeComponent();
        modelo = new EquipesViewModel(this, campeonatoId, repositorio, toast);
        BindingContext = modelo;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await modelo.CarregarAsync();
    }
}

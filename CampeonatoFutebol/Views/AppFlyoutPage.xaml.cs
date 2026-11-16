using CampeonatoFutebol.Core.Data;
using CampeonatoFutebol.UI;

namespace CampeonatoFutebol.Views;

public partial class AppFlyoutPage : FlyoutPage
{
    private readonly CampeonatoRepositorio repositorio;
    private readonly IToastService toast;

    public AppFlyoutPage(CampeonatoRepositorio repositorio, IToastService toast)
    {
        this.repositorio = repositorio;
        this.toast = toast;
        InitializeComponent();
        Detail = NovaPilhaInicial();
    }

    private NavigationPage NovaPilhaInicial() => Navegacao.Criar(new InicioPage(CriarCampeonatos));

    private CampeonatosPage CriarCampeonatos() => new(repositorio, toast);

    private void AoAbrirInicio(object? sender, EventArgs e)
    {
        IsPresented = false;
        if (Detail is not NavigationPage { CurrentPage: InicioPage })
            Detail = NovaPilhaInicial();
    }

    private async void AoAbrirCampeonatos(object? sender, EventArgs e)
    {
        IsPresented = false;
        if (Detail is NavigationPage { CurrentPage: InicioPage } pilha)
            await pilha.PushAsync(CriarCampeonatos());
        else if (Detail is not NavigationPage { CurrentPage: CampeonatosPage })
            Detail = Navegacao.Criar(CriarCampeonatos());
    }
}

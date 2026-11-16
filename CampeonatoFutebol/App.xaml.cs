using CampeonatoFutebol.Views;
using Microsoft.Extensions.DependencyInjection;

namespace CampeonatoFutebol;

public partial class App : Application
{
    private readonly IServiceProvider _services;

    public App(IServiceProvider services)
    {
        InitializeComponent();
        UserAppTheme = AppTheme.Light;
        _services = services;
    }

    protected override Window CreateWindow(IActivationState? activationState) =>
        new(_services.GetRequiredService<AppFlyoutPage>()) { Title = "Campeonato de Futebol" };
}

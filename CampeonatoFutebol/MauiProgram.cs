using System.Globalization;
using CampeonatoFutebol.Core.Data;
using CampeonatoFutebol.Services;
using CampeonatoFutebol.UI;
using CampeonatoFutebol.Views;
using Microsoft.Extensions.DependencyInjection;

namespace CampeonatoFutebol;

public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        var cultura = CultureInfo.GetCultureInfo("pt-BR");
        CultureInfo.DefaultThreadCurrentCulture = cultura;
        CultureInfo.DefaultThreadCurrentUICulture = cultura;

        var builder = MauiApp.CreateBuilder().UseMauiApp<App>();
        builder.Services.AddSingleton(_ => new CampeonatoRepositorio(
            Path.Combine(FileSystem.AppDataDirectory, "campeonatos.sqlite3")));
        builder.Services.AddSingleton<IToastService, ToastService>();
        builder.Services.AddTransient<AppFlyoutPage>();
        return builder.Build();
    }
}

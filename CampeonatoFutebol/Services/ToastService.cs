using CampeonatoFutebol.UI;

namespace CampeonatoFutebol.Services;

/// <summary>
/// Mostra avisos breves. No Android usa o Toast nativo; no Windows, que não tem equivalente,
/// sobrepõe uma barra temporária na parte de baixo da tela visível.
/// </summary>
public sealed class ToastService : IToastService
{
    public Task ShowAsync(Page page, string message)
    {
        return MainThread.InvokeOnMainThreadAsync(() =>
        {
#if ANDROID
            Android.Widget.Toast.MakeText(Android.App.Application.Context, message,
                Android.Widget.ToastLength.Short)?.Show();
#elif WINDOWS
            if (TelaVisivel(page) is ContentPage content && content.Content is View current)
                MostrarBarra(content, current, message);
#endif
        });
    }

#if WINDOWS
    private static Page? TelaVisivel(Page? page) => page switch
    {
        FlyoutPage flyout => TelaVisivel(flyout.Detail),
        NavigationPage nav => TelaVisivel(nav.CurrentPage),
        TabbedPage tabs => TelaVisivel(tabs.CurrentPage),
        _ => page
    };

    // Envolve o conteúdo da página em um Grid (uma única vez) para sobrepor o aviso; um aviso novo substitui o anterior.
    private static async void MostrarBarra(ContentPage page, View current, string message)
    {
        const string id = "toast-acoes";
        Grid layer;
        if (current is Grid existente && existente.AutomationId == id)
        {
            layer = existente;
            while (layer.Children.Count > 1)
                layer.Children.RemoveAt(1);
        }
        else
        {
            page.Content = null;
            layer = new Grid { AutomationId = id };
            layer.Add(current);
            page.Content = layer;
        }

        var texto = new Label { Text = message, TextColor = Colors.White, FontSize = 14 };
        SemanticProperties.SetDescription(texto, message);
        var aviso = new Border
        {
            Content = texto,
            Padding = new Thickness(20, 12),
            Margin = new Thickness(20, 0, 20, 18),
            HorizontalOptions = LayoutOptions.Center,
            VerticalOptions = LayoutOptions.End,
            BackgroundColor = Color.FromArgb("#0D3B32"),
            StrokeThickness = 0,
            StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = 12 },
            InputTransparent = true
        };
        layer.Add(aviso);
        SemanticScreenReader.Default.Announce(message);
        await Task.Delay(2600);
        layer.Children.Remove(aviso);
    }
#endif
}

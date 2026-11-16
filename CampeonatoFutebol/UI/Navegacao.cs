namespace CampeonatoFutebol.UI;

internal static class Navegacao
{
    internal static readonly Color Verde = Color.FromArgb("#0D3B32");

    internal static NavigationPage Criar(Page pagina) => new(pagina)
    {
        BarBackgroundColor = Verde,
        BarTextColor = Colors.White
    };
}

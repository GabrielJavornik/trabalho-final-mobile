using System.Globalization;
using CampeonatoFutebol.Core.Models;

namespace CampeonatoFutebol.UI;

public sealed class EscudoDaEquipeConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        value is Equipe equipe
            ? ImagemDeEscudo.CriarFonte(equipe.Escudo, equipe.EscudoPersonalizado)
            : ImageSource.FromFile(Equipe.EscudoPadrao);

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        BindableProperty.UnsetValue;
}

using System.Globalization;

namespace CampeonatoFutebol.Core.Services;

public static class Busca
{
    internal static StringComparer ComparadorNomes { get; } =
        StringComparer.Create(CultureInfo.GetCultureInfo("pt-BR"), ignoreCase: true);

    private static readonly CompareInfo Comparacao = CultureInfo.GetCultureInfo("pt-BR").CompareInfo;

    public static bool PorNome(string nome, string? consulta)
    {
        return string.IsNullOrWhiteSpace(consulta) || Comparacao.IndexOf(
            nome, consulta.Trim(), CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace) >= 0;
    }
}

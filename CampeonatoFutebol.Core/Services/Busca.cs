using System.Globalization;

namespace CampeonatoFutebol.Core.Services;

/// <summary>Comparação de nomes em pt-BR, sem diferenciar maiúsculas nem acentos na busca.</summary>
public static class Busca
{
    internal static StringComparer ComparadorNomes { get; } =
        StringComparer.Create(CultureInfo.GetCultureInfo("pt-BR"), ignoreCase: true);

    private static readonly CompareInfo Comparacao = CultureInfo.GetCultureInfo("pt-BR").CompareInfo;

    // Consulta vazia aceita qualquer nome.
    public static bool PorNome(string nome, string? consulta)
    {
        return string.IsNullOrWhiteSpace(consulta) || Comparacao.IndexOf(
            nome, consulta.Trim(), CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace) >= 0;
    }
}

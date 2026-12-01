namespace CampeonatoFutebol.Core.Models;

/// <summary>Uma linha da tabela de classificação. Vitória vale 3 pontos e empate vale 1.</summary>
public sealed record LinhaClassificacao(
    int Posicao,
    Equipe Equipe,
    int Jogos,
    int Vitorias,
    int Empates,
    int Derrotas,
    long GolsMarcados,
    long GolsSofridos)
{
    public long SaldoGols => GolsMarcados - GolsSofridos;
    public long Pontos => 3L * Vitorias + Empates;
}

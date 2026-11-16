namespace CampeonatoFutebol.Core.Models;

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

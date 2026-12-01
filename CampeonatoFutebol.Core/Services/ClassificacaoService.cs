using CampeonatoFutebol.Core.Models;

namespace CampeonatoFutebol.Core.Services;

/// <summary>
/// Calcula a classificação a partir das partidas finalizadas. Critérios de desempate:
/// pontos, saldo de gols, gols marcados e nome da equipe.
/// </summary>
public static class ClassificacaoService
{
    public static IReadOnlyList<LinhaClassificacao> Calcular(
        IEnumerable<Equipe> equipes, IEnumerable<Partida> partidas)
    {
        var tabela = equipes.ToDictionary(equipe => equipe.Id, equipe => new Estatisticas(equipe));

        foreach (var partida in partidas)
        {
            // Ignora partidas agendadas e dados inconsistentes em vez de interromper o cálculo.
            if (!partida.Finalizada || partida.MandanteId == partida.VisitanteId ||
                partida.GolsMandante is not (int golsMandante and >= 0) ||
                partida.GolsVisitante is not (int golsVisitante and >= 0) ||
                !tabela.TryGetValue(partida.MandanteId, out var mandante) ||
                !tabela.TryGetValue(partida.VisitanteId, out var visitante) ||
                mandante.Equipe.CampeonatoId != partida.CampeonatoId ||
                visitante.Equipe.CampeonatoId != partida.CampeonatoId)
            {
                continue;
            }

            mandante.Registrar(golsMandante, golsVisitante);
            visitante.Registrar(golsVisitante, golsMandante);
        }

        return tabela.Values
            .Select(item => item.CriarLinha())
            .OrderByDescending(linha => linha.Pontos)
            .ThenByDescending(linha => linha.SaldoGols)
            .ThenByDescending(linha => linha.GolsMarcados)
            .ThenBy(linha => linha.Equipe.Nome, Busca.ComparadorNomes)
            .ThenBy(linha => linha.Equipe.Id)
            .Select((linha, indice) => linha with { Posicao = indice + 1 })
            .ToArray();
    }

    private sealed class Estatisticas(Equipe equipe)
    {
        public Equipe Equipe { get; } = equipe;
        private int Jogos { get; set; }
        private int Vitorias { get; set; }
        private int Empates { get; set; }
        private int Derrotas { get; set; }
        private long GolsMarcados { get; set; }
        private long GolsSofridos { get; set; }

        public void Registrar(int golsMarcados, int golsSofridos)
        {
            Jogos++;
            GolsMarcados += golsMarcados;
            GolsSofridos += golsSofridos;

            if (golsMarcados > golsSofridos)
                Vitorias++;
            else if (golsMarcados == golsSofridos)
                Empates++;
            else
                Derrotas++;
        }

        public LinhaClassificacao CriarLinha() => new(
            0, Equipe, Jogos, Vitorias, Empates, Derrotas, GolsMarcados, GolsSofridos);
    }
}

using CampeonatoFutebol.Core.Data;
using CampeonatoFutebol.Core.Models;
using CampeonatoFutebol.Core.Services;

namespace CampeonatoFutebol.ViewModels;

public sealed class ClassificacaoViewModel(Page pagina, int campeonatoId, CampeonatoRepositorio repositorio)
    : TelaViewModel(pagina)
{
    private IReadOnlyList<LinhaClassificacao> linhas = [];

    public IReadOnlyList<LinhaClassificacao> Linhas
    {
        get => linhas;
        private set
        {
            if (Alterar(ref linhas, value))
                Notificar(nameof(Vazia));
        }
    }

    public bool Vazia => Linhas.Count == 0;

    public Task CarregarAsync() => ExecutarAsync(async () =>
    {
        var (equipes, partidas) = await repositorio.CarregarDadosCampeonatoAsync(campeonatoId);
        Linhas = ClassificacaoService.Calcular(equipes, partidas);
    });
}

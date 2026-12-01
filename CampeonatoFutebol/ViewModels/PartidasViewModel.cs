using System.Globalization;
using System.Windows.Input;
using CampeonatoFutebol.Core.Data;
using CampeonatoFutebol.Core.Models;
using CampeonatoFutebol.Core.Services;
using CampeonatoFutebol.UI;
using CampeonatoFutebol.Views;

namespace CampeonatoFutebol.ViewModels;

public sealed class PartidasViewModel : TelaViewModel
{
    private readonly Page pagina;
    private readonly int campeonatoId;
    private readonly CampeonatoRepositorio repositorio;
    private readonly IToastService toast;
    private List<PartidaItem> partidas = [];
    private IReadOnlyList<PartidaItem> itens = [];
    private string? consulta;
    private string filtro = "todas";

    public PartidasViewModel(Page pagina, int campeonatoId, CampeonatoRepositorio repositorio, IToastService toast) : base(pagina)
    {
        this.pagina = pagina;
        this.campeonatoId = campeonatoId;
        this.repositorio = repositorio;
        this.toast = toast;
        Nova = Comando(() => AbrirFormularioAsync(null));
    }

    public string? Consulta
    {
        get => consulta;
        set
        {
            if (Alterar(ref consulta, value))
                Filtrar();
        }
    }

    public string Filtro
    {
        get => filtro;
        set
        {
            if (value is not null && Alterar(ref filtro, value))
                Filtrar();
        }
    }

    public IReadOnlyList<PartidaItem> Itens
    {
        get => itens;
        private set
        {
            if (Alterar(ref itens, value))
                Notificar(nameof(Vazio));
        }
    }

    public bool Vazio => Itens.Count == 0;
    public string MensagemVazia => partidas.Count == 0
        ? "Nenhuma partida cadastrada."
        : "Nenhuma partida encontrada.";
    public ICommand Nova { get; }

    public Task CarregarAsync() => ExecutarAsync(LerAsync);

    private async Task LerAsync()
    {
        var (equipes, dados) = await repositorio.CarregarDadosCampeonatoAsync(campeonatoId);
        // As chaves estrangeiras garantem que mandante e visitante existem na lista de equipes.
        var porId = equipes.ToDictionary(e => e.Id);
        partidas = dados.Select(p =>
        {
            var mandante = porId[p.MandanteId];
            var visitante = porId[p.VisitanteId];
            return new PartidaItem(p, mandante, visitante, Comando(() => AbrirFormularioAsync(p)),
                Comando(() => ExcluirAsync(p, mandante, visitante)));
        }).ToList();
        Filtrar();
    }

    private void Filtrar()
    {
        var porSituacao = Filtro switch
        {
            "agendadas" => partidas.Where(p => !p.Dados.Finalizada),
            "finalizadas" => partidas.Where(p => p.Dados.Finalizada),
            _ => partidas
        };

        // A busca encontra a partida pelo nome de qualquer uma das duas equipes.
        Itens = porSituacao.Where(p => Busca.PorNome(p.Mandante.Nome, Consulta) ||
                                       Busca.PorNome(p.Visitante.Nome, Consulta)).ToArray();
        Notificar(nameof(MensagemVazia));
    }

    private async Task AbrirFormularioAsync(Partida? item)
    {
        var equipes = await repositorio.ListarEquipesAsync(campeonatoId);
        if (equipes.Count < 2)
        {
            await AvisarAsync("Cadastre pelo menos duas equipes na aba Equipes para agendar uma partida.");
            return;
        }

        await pagina.Navigation.PushModalAsync(new PartidaFormularioPage(campeonatoId, equipes, item, repositorio,
            async mensagem =>
            {
                await CarregarAsync();
                await toast.ShowAsync(pagina, mensagem);
            }));
    }

    private async Task ExcluirAsync(Partida item, Equipe mandante, Equipe visitante)
    {
        var confirmou = await pagina.DisplayAlertAsync("Excluir partida",
            $"Excluir a partida entre {mandante.Nome} e {visitante.Nome}?", "Excluir", "Cancelar");

        if (!confirmou)
            return;

        await repositorio.ExcluirPartidaAsync(item.Id);
        // LerAsync em vez de CarregarAsync: o comando já está em execução e CarregarAsync seria ignorado.
        await LerAsync();
        await toast.ShowAsync(pagina, "Partida excluída.");
    }
}

public sealed record PartidaItem(Partida Dados, Equipe Mandante, Equipe Visitante, ICommand Editar, ICommand Excluir)
{
    public string Situacao => Dados.Finalizada ? "FINALIZADA" : "AGENDADA";
    public string Placar => Dados.Finalizada ? $"{Dados.GolsMandante} × {Dados.GolsVisitante}" : "×";
    public string DataLocal =>
        Dados.DataHora.ToString("dd/MM/yyyy 'às' HH:mm", CultureInfo.GetCultureInfo("pt-BR")) + $" • {Dados.Local}";
}

using System.Windows.Input;
using CampeonatoFutebol.Core.Data;
using CampeonatoFutebol.Core.Models;
using CampeonatoFutebol.Core.Services;
using CampeonatoFutebol.UI;
using CampeonatoFutebol.Views;

namespace CampeonatoFutebol.ViewModels;

public sealed class EquipesViewModel : TelaViewModel
{
    private readonly Page pagina;
    private readonly int campeonatoId;
    private readonly CampeonatoRepositorio repositorio;
    private readonly IToastService toast;
    private List<Equipe> equipes = [];
    private IReadOnlyList<EquipeItem> itens = [];
    private string? consulta;

    public EquipesViewModel(Page pagina, int campeonatoId, CampeonatoRepositorio repositorio, IToastService toast) : base(pagina)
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
            {
                Filtrar();
                Notificar(nameof(MensagemVazia));
            }
        }
    }

    public IReadOnlyList<EquipeItem> Itens
    {
        get => itens;
        private set
        {
            if (Alterar(ref itens, value))
                Notificar(nameof(Vazio));
        }
    }

    public bool Vazio => Itens.Count == 0;
    public string MensagemVazia => string.IsNullOrWhiteSpace(Consulta)
        ? "Nenhuma equipe cadastrada."
        : "Nenhuma equipe encontrada.";
    public ICommand Nova { get; }

    public Task CarregarAsync() => ExecutarAsync(LerAsync);

    private async Task LerAsync()
    {
        equipes = await repositorio.ListarEquipesAsync(campeonatoId);
        Filtrar();
    }

    private void Filtrar() => Itens = equipes.Where(e => Busca.PorNome(e.Nome, Consulta))
        .Select(e => new EquipeItem(e, Comando(() => AbrirFormularioAsync(e)), Comando(() => ExcluirAsync(e))))
        .ToArray();

    private Task AbrirFormularioAsync(Equipe? item) =>
        pagina.Navigation.PushModalAsync(new EquipeFormularioPage(campeonatoId, item, repositorio,
            async mensagem =>
            {
                await CarregarAsync();
                await toast.ShowAsync(pagina, mensagem);
            }));

    private async Task ExcluirAsync(Equipe item)
    {
        var confirmou = await pagina.DisplayAlertAsync("Excluir equipe",
            $"Excluir “{item.Nome}”?", "Excluir", "Cancelar");

        if (!confirmou)
            return;

        await repositorio.ExcluirEquipeAsync(item.Id);
        // LerAsync em vez de CarregarAsync: o comando já está em execução e CarregarAsync seria ignorado.
        await LerAsync();
        await toast.ShowAsync(pagina, "Equipe excluída.");
    }
}

public sealed record EquipeItem(Equipe Dados, ICommand Editar, ICommand Excluir);

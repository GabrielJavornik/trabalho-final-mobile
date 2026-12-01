using System.Windows.Input;
using CampeonatoFutebol.Core.Data;
using CampeonatoFutebol.Core.Models;
using CampeonatoFutebol.Core.Services;
using CampeonatoFutebol.UI;
using CampeonatoFutebol.Views;

namespace CampeonatoFutebol.ViewModels;

public sealed class CampeonatosViewModel : TelaViewModel
{
    private readonly Page pagina;
    private readonly CampeonatoRepositorio repositorio;
    private readonly IToastService toast;
    private readonly Func<Task> concluirEntrada;
    private List<Campeonato> campeonatos = [];
    private IReadOnlyList<CampeonatoItem> itens = [];
    private string? consulta;
    private string? nomeNovo;

    public CampeonatosViewModel(Page pagina, CampeonatoRepositorio repositorio, IToastService toast,
        Func<Task> concluirEntrada) : base(pagina)
    {
        this.pagina = pagina;
        this.repositorio = repositorio;
        this.toast = toast;
        this.concluirEntrada = concluirEntrada;
        Adicionar = Comando(AdicionarAsync);
    }

    public string? NomeNovo
    {
        get => nomeNovo;
        set => Alterar(ref nomeNovo, value);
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

    public IReadOnlyList<CampeonatoItem> Itens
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
        ? "Nenhum campeonato cadastrado."
        : "Nenhum campeonato encontrado.";
    public ICommand Adicionar { get; }

    public Task CarregarAsync() => ExecutarAsync(LerAsync);

    private async Task LerAsync()
    {
        campeonatos = await repositorio.ListarCampeonatosAsync();
        Filtrar();
    }

    private void Filtrar() => Itens = campeonatos.Where(c => Busca.PorNome(c.Nome, Consulta))
        .Select(c => new CampeonatoItem(c,
            Comando(() => AbrirCampeonatoAsync(c)),
            Comando(() => AbrirFormularioAsync(c)),
            Comando(() => ExcluirAsync(c))))
        .ToArray();

    private Task AbrirCampeonatoAsync(Campeonato campeonato) =>
        pagina.Navigation.PushAsync(new CampeonatoTabsPage(campeonato, repositorio, toast));

    private Task AbrirFormularioAsync(Campeonato item) =>
        pagina.Navigation.PushModalAsync(new CampeonatoFormularioPage(item, repositorio,
            async mensagem =>
            {
                await CarregarAsync();
                await toast.ShowAsync(pagina, mensagem);
            }));

    private async Task ExcluirAsync(Campeonato item)
    {
        var confirmou = await pagina.DisplayAlertAsync("Excluir campeonato",
            $"Excluir “{item.Nome}”?", "Excluir", "Cancelar");

        if (!confirmou)
            return;

        await repositorio.ExcluirCampeonatoAsync(item.Id);
        // LerAsync em vez de CarregarAsync: o comando já está em execução e CarregarAsync seria ignorado.
        await LerAsync();
        await toast.ShowAsync(pagina, "Campeonato excluído.");
    }

    private async Task AdicionarAsync()
    {
        var nome = NomeNovo?.Trim();
        if (string.IsNullOrEmpty(nome))
        {
            await AvisarAsync("Informe o nome do campeonato.");
            return;
        }

        await repositorio.SalvarCampeonatoAsync(new Campeonato { Nome = nome });
        NomeNovo = "";
        Consulta = "";
        await LerAsync();
        await concluirEntrada();
        await toast.ShowAsync(pagina, "Campeonato adicionado.");
    }
}

public sealed record CampeonatoItem(Campeonato Dados, ICommand Abrir, ICommand Editar, ICommand Excluir)
{
    public string Situacao => Dados.Ativo ? "ATIVO" : "INATIVO";
    public bool TemDescricao => !string.IsNullOrWhiteSpace(Dados.Descricao);
}

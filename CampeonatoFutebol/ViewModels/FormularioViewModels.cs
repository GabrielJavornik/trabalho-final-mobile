using System.Diagnostics;
using System.Globalization;
using System.Windows.Input;
using CampeonatoFutebol.Core.Data;
using CampeonatoFutebol.Core.Models;
using CampeonatoFutebol.Core.Services;
using CampeonatoFutebol.UI;

namespace CampeonatoFutebol.ViewModels;

/// <summary>
/// Base dos formulários modais. <see cref="GravarAsync"/> devolve a mensagem de sucesso
/// ou null quando a validação falha, mantendo o formulário aberto.
/// </summary>
public abstract class FormularioViewModel : TelaViewModel
{
    private readonly Page pagina;
    private readonly Func<string, Task> aoSalvar;
    private string? erroDeValidacao;

    protected FormularioViewModel(Page pagina, Func<string, Task> aoSalvar, bool editando) : base(pagina)
    {
        this.pagina = pagina;
        this.aoSalvar = aoSalvar;
        Editando = editando;
        Salvar = Comando(SalvarAsync);
        Cancelar = Comando(async () => await pagina.Navigation.PopModalAsync());
    }

    protected bool Editando { get; }
    public ICommand Salvar { get; }
    public ICommand Cancelar { get; }

    public string? ErroDeValidacao
    {
        get => erroDeValidacao;
        protected set
        {
            if (Alterar(ref erroDeValidacao, value))
                Notificar(nameof(TemErroDeValidacao));
        }
    }

    public bool TemErroDeValidacao => ErroDeValidacao is not null;

    protected abstract Task<string?> GravarAsync();

    private async Task SalvarAsync()
    {
        ErroDeValidacao = null;
        var mensagem = await GravarAsync();
        if (mensagem is null)
            return;

        await pagina.Navigation.PopModalAsync();
        await aoSalvar(mensagem);
    }
}

public sealed class CampeonatoFormularioViewModel : FormularioViewModel
{
    private readonly CampeonatoRepositorio repositorio;
    private readonly int id;

    public CampeonatoFormularioViewModel(Page pagina, CampeonatoRepositorio repositorio, Campeonato item,
        Func<string, Task> aoSalvar) : base(pagina, aoSalvar, editando: true)
    {
        this.repositorio = repositorio;
        id = item.Id;
        Nome = item.Nome;
        Descricao = item.Descricao;
        Ativo = item.Ativo;
    }

    public string Titulo => "Editar campeonato";
    public string Nome { get; set; }
    public string Descricao { get; set; }
    public bool Ativo { get; set; }

    protected override async Task<string?> GravarAsync()
    {
        var nome = Nome?.Trim();
        if (string.IsNullOrEmpty(nome))
        {
            ErroDeValidacao = "Informe o nome do campeonato.";
            return null;
        }

        await repositorio.SalvarCampeonatoAsync(new Campeonato
        {
            Id = id, Nome = nome, Descricao = Descricao, Ativo = Ativo
        });
        return "Campeonato salvo.";
    }
}

public sealed record OpcaoEscudo(string Nome, string Arquivo);

public sealed class EquipeFormularioViewModel : FormularioViewModel
{
    private readonly CampeonatoRepositorio repositorio;
    private readonly int id;
    private readonly int campeonatoId;
    private OpcaoEscudo escudo;
    private byte[]? escudoPersonalizado;

    public EquipeFormularioViewModel(Page pagina, CampeonatoRepositorio repositorio, int campeonatoId,
        Equipe? item, Func<string, Task> aoSalvar) : base(pagina, aoSalvar, item is not null)
    {
        this.repositorio = repositorio;
        this.campeonatoId = campeonatoId;
        id = item?.Id ?? 0;
        Nome = item?.Nome ?? "";
        Escudos = [.. EscudosBrasileirao.Opcoes];

        // Escudos azul e vermelho saíram do catálogo, mas continuam disponíveis para equipes que já os usam.
        var legado = item?.Escudo switch
        {
            "escudo_azul.png" => new OpcaoEscudo("Azul (escudo anterior)", "escudo_azul.png"),
            "escudo_vermelho.png" => new OpcaoEscudo("Vermelho (escudo anterior)", "escudo_vermelho.png"),
            _ => null
        };

        if (legado is not null && Escudos.All(e => e.Arquivo != legado.Arquivo))
            Escudos.Add(legado);

        escudo = Escudos.FirstOrDefault(e => e.Arquivo == item?.Escudo) ?? Padrao;
        escudoPersonalizado = item?.EscudoPersonalizado;
        EscolherImagem = Comando(EscolherImagemAsync);
        UsarEscudoPadrao = Comando(RestaurarEscudoPadraoAsync);
    }

    public string Titulo => Editando ? "Editar equipe" : "Nova equipe";
    public string Nome { get; set; }
    public List<OpcaoEscudo> Escudos { get; }
    public ICommand EscolherImagem { get; }
    public ICommand UsarEscudoPadrao { get; }

    public OpcaoEscudo Escudo
    {
        get => escudo;
        set
        {
            if (value is not null && Alterar(ref escudo, value))
                AtualizarPrevia();
        }
    }

    public bool Personalizado => escudoPersonalizado is { Length: > 0 };
    public bool UsaModelo => !Personalizado;
    public bool PodeRestaurar => Personalizado || Escudo.Arquivo != Equipe.EscudoPadrao;
    public string RotuloEscolherImagem => Personalizado ? "Trocar imagem" : "Escolher imagem";
    public ImageSource ImagemEscudo => ImagemDeEscudo.CriarFonte(Escudo.Arquivo, escudoPersonalizado);

    private OpcaoEscudo Padrao => Escudos.First(e => e.Arquivo == Equipe.EscudoPadrao);

    private async Task EscolherImagemAsync()
    {
        try
        {
            var imagem = await ImagemDeEscudo.EscolherAsync();
            if (imagem is null)
                return;

            escudoPersonalizado = imagem;
            AtualizarPrevia();
        }
        catch (OperationCanceledException)
        {
            // Fechar o seletor sem escolher arquivo mantém a imagem anterior.
        }
        catch (Exception erro) when (erro is not RegraNegocioException)
        {
            Debug.WriteLine(erro);
            await AvisarAsync("Não foi possível ler o arquivo selecionado. Escolha outra imagem.");
        }
    }

    private Task RestaurarEscudoPadraoAsync()
    {
        escudoPersonalizado = null;
        Alterar(ref escudo, Padrao, nameof(Escudo));
        AtualizarPrevia();
        return Task.CompletedTask;
    }

    private void AtualizarPrevia()
    {
        Notificar(nameof(ImagemEscudo));
        Notificar(nameof(Personalizado));
        Notificar(nameof(UsaModelo));
        Notificar(nameof(PodeRestaurar));
        Notificar(nameof(RotuloEscolherImagem));
    }

    protected override async Task<string?> GravarAsync()
    {
        var nome = Nome?.Trim();
        if (string.IsNullOrEmpty(nome))
        {
            ErroDeValidacao = "Informe o nome da equipe.";
            return null;
        }

        await repositorio.SalvarEquipeAsync(new Equipe
        {
            Id = id, CampeonatoId = campeonatoId, Nome = nome, Escudo = Escudo.Arquivo,
            EscudoPersonalizado = escudoPersonalizado
        });
        return "Equipe salva.";
    }
}

public sealed class PartidaFormularioViewModel : FormularioViewModel
{
    private readonly CampeonatoRepositorio repositorio;
    private readonly int id;
    private readonly int campeonatoId;
    private bool finalizada;

    public PartidaFormularioViewModel(Page pagina, CampeonatoRepositorio repositorio, int campeonatoId,
        List<Equipe> equipes, Partida? item, Func<string, Task> aoSalvar)
        : base(pagina, aoSalvar, item is not null)
    {
        this.repositorio = repositorio;
        this.campeonatoId = campeonatoId;
        id = item?.Id ?? 0;
        Equipes = equipes;
        Mandante = equipes.Find(e => e.Id == item?.MandanteId);
        Visitante = equipes.Find(e => e.Id == item?.VisitanteId);
        Data = item?.DataHora.Date ?? DateTime.Today;
        Horario = item?.DataHora.TimeOfDay ?? new TimeSpan(19, 0, 0);
        Local = item?.Local ?? "";
        GolsMandante = item?.GolsMandante?.ToString(CultureInfo.InvariantCulture) ?? "";
        GolsVisitante = item?.GolsVisitante?.ToString(CultureInfo.InvariantCulture) ?? "";
        finalizada = item?.Finalizada ?? false;
    }

    public string Titulo => Editando ? "Editar partida" : "Nova partida";
    public List<Equipe> Equipes { get; }
    public Equipe? Mandante { get; set; }
    public Equipe? Visitante { get; set; }
    public DateTime? Data { get; set; }
    public TimeSpan? Horario { get; set; }
    public string Local { get; set; }
    public string? GolsMandante { get; set; }
    public string? GolsVisitante { get; set; }

    public bool Finalizada
    {
        get => finalizada;
        set => Alterar(ref finalizada, value);
    }

    protected override async Task<string?> GravarAsync()
    {
        if (Mandante is null || Visitante is null)
        {
            ErroDeValidacao = "Selecione a equipe mandante e a equipe visitante.";
            return null;
        }

        if (Mandante.Id == Visitante.Id)
        {
            ErroDeValidacao = "Escolha duas equipes diferentes para a partida.";
            return null;
        }

        if (Data is not DateTime data || Horario is not TimeSpan horario)
        {
            ErroDeValidacao = "Informe a data e o horário da partida.";
            return null;
        }

        var local = Local?.Trim();
        if (string.IsNullOrEmpty(local))
        {
            ErroDeValidacao = "Informe o local da partida.";
            return null;
        }

        int? golsMandante = null;
        int? golsVisitante = null;
        if (Finalizada)
        {
            if (!LerGols(GolsMandante, out int primeiro) || !LerGols(GolsVisitante, out int segundo))
            {
                ErroDeValidacao = "Informe um número inteiro maior ou igual a zero para cada equipe.";
                return null;
            }

            golsMandante = primeiro;
            golsVisitante = segundo;
        }

        await repositorio.SalvarPartidaAsync(new Partida
        {
            Id = id,
            CampeonatoId = campeonatoId,
            MandanteId = Mandante.Id,
            VisitanteId = Visitante.Id,
            DataHora = data.Date.Add(horario),
            Local = local,
            GolsMandante = golsMandante,
            GolsVisitante = golsVisitante,
            Finalizada = Finalizada
        });
        return Finalizada ? "Resultado salvo." : "Partida agendada.";
    }

    // Aceita apenas dígitos: sem sinal, separador de milhar ou casas decimais.
    private static bool LerGols(string? texto, out int gols) =>
        int.TryParse(texto?.Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out gols);
}

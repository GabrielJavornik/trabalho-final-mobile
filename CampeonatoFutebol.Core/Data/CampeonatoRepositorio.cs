using CampeonatoFutebol.Core.Models;
using CampeonatoFutebol.Core.Services;
using SQLite;

namespace CampeonatoFutebol.Core.Data;

/// <summary>
/// Acesso ao banco SQLite do aplicativo. Valida as regras de negócio antes de gravar
/// e executa uma operação por vez, cada uma em sua própria conexão.
/// </summary>
public sealed class CampeonatoRepositorio(string caminhoBanco)
{
    private readonly string _caminhoBanco = Path.GetFullPath(caminhoBanco);
    private readonly SemaphoreSlim _fila = new(1, 1);
    private bool _esquemaPronto;

    public Task<List<Campeonato>> ListarCampeonatosAsync() => ExecutarAsync(banco =>
        banco.Table<Campeonato>().ToList()
            .OrderBy(item => item.Nome, Busca.ComparadorNomes).ThenBy(item => item.Id).ToList());

    public Task<List<Equipe>> ListarEquipesAsync(int campeonatoId) =>
        ExecutarAsync(banco => LerEquipes(banco, campeonatoId));

    public Task<List<Partida>> ListarPartidasAsync(int campeonatoId) =>
        ExecutarAsync(banco => LerPartidas(banco, campeonatoId));

    // Lê equipes e partidas na mesma transação para que as duas listas fiquem consistentes entre si.
    public Task<(List<Equipe> Equipes, List<Partida> Partidas)> CarregarDadosCampeonatoAsync(int campeonatoId) =>
        ExecutarAsync(banco =>
        {
            banco.BeginTransaction();
            try
            {
                var equipes = LerEquipes(banco, campeonatoId);
                var partidas = LerPartidas(banco, campeonatoId);
                banco.Commit();
                return (equipes, partidas);
            }
            catch
            {
                banco.Rollback();
                throw;
            }
        });

    public Task SalvarCampeonatoAsync(Campeonato item) => ExecutarAsync(banco =>
    {
        item.Nome = Preencher(item.Nome, "Informe o nome do campeonato.");
        item.Descricao = item.Descricao?.Trim() ?? "";
        Gravar(banco, item, item.Id, "Este campeonato não existe mais.");
    });

    public Task SalvarEquipeAsync(Equipe item) => ExecutarAsync(banco =>
    {
        item.Nome = Preencher(item.Nome, "Informe o nome da equipe.");
        item.Escudo = string.IsNullOrWhiteSpace(item.Escudo) ? Equipe.EscudoPadrao : item.Escudo.Trim();
        if (item.EscudoPersonalizado is { Length: 0 })
            throw new RegraNegocioException("A imagem do escudo está vazia.");

        if (item.EscudoPersonalizado is { Length: > Equipe.LimiteEscudoPersonalizadoBytes })
            throw new RegraNegocioException("A imagem do escudo deve ter no máximo 2 MB.");

        banco.RunInTransaction(() =>
        {
            ExigirCampeonato(banco, item.CampeonatoId);

            // Uma equipe com partidas não pode trocar de campeonato, senão as partidas ficariam inconsistentes.
            var anterior = item.Id == 0 ? null : banco.Find<Equipe>(item.Id);
            if (anterior is not null && anterior.CampeonatoId != item.CampeonatoId &&
                EquipeTemPartida(banco, item.Id))
            {
                throw new RegraNegocioException(
                    "Esta equipe está vinculada a uma partida e não pode mudar de campeonato.");
            }

            Gravar(banco, item, item.Id, "Esta equipe não existe mais.");
        });
    });

    public Task SalvarPartidaAsync(Partida item) => ExecutarAsync(banco =>
    {
        if (item.MandanteId <= 0 || item.VisitanteId <= 0)
            throw new RegraNegocioException("Selecione a equipe mandante e a equipe visitante.");

        if (item.MandanteId == item.VisitanteId)
            throw new RegraNegocioException("A equipe mandante e a visitante devem ser diferentes.");

        if (item.DataHora == default)
            throw new RegraNegocioException("Informe a data e o horário da partida.");

        item.Local = Preencher(item.Local, "Informe o local da partida.");
        if (item.Finalizada)
        {
            if (item.GolsMandante is not >= 0 || item.GolsVisitante is not >= 0)
                throw new RegraNegocioException("Informe um número inteiro maior ou igual a zero para cada equipe.");
        }
        else
        {
            // Partida agendada não tem placar.
            item.GolsMandante = null;
            item.GolsVisitante = null;
        }

        banco.RunInTransaction(() =>
        {
            ExigirCampeonato(banco, item.CampeonatoId);
            var mandante = banco.Find<Equipe>(item.MandanteId);
            var visitante = banco.Find<Equipe>(item.VisitanteId);
            if (mandante?.CampeonatoId != item.CampeonatoId || visitante?.CampeonatoId != item.CampeonatoId)
                throw new RegraNegocioException("As duas equipes devem pertencer a este campeonato.");

            Gravar(banco, item, item.Id, "Esta partida não existe mais.");
        });
    });

    public Task ExcluirCampeonatoAsync(int id) => ExecutarAsync(banco =>
    {
        banco.RunInTransaction(() =>
        {
            if (banco.Table<Partida>().Where(item => item.CampeonatoId == id).Count() != 0 ||
                banco.Table<Equipe>().Where(item => item.CampeonatoId == id).Count() != 0)
            {
                throw new RegraNegocioException(
                    "Este campeonato tem equipes ou partidas. Exclua primeiro as partidas e depois as equipes.");
            }

            if (banco.Delete<Campeonato>(id) == 0)
                throw new RegraNegocioException("Este campeonato não existe mais.");
        });
    });

    public Task ExcluirEquipeAsync(int id) => ExecutarAsync(banco =>
    {
        banco.RunInTransaction(() =>
        {
            if (EquipeTemPartida(banco, id))
                throw new RegraNegocioException(
                    "Esta equipe está vinculada a uma partida. Exclua ou edite a partida antes de excluir a equipe.");

            if (banco.Delete<Equipe>(id) == 0)
                throw new RegraNegocioException("Esta equipe não existe mais.");
        });
    });

    public Task ExcluirPartidaAsync(int id) => ExecutarAsync(banco =>
    {
        if (banco.Delete<Partida>(id) == 0)
            throw new RegraNegocioException("Esta partida não existe mais.");
    });

    // Serializa o acesso ao banco com um semáforo e executa a operação fora da thread da interface.
    private Task ExecutarAsync(Action<SQLiteConnection> operacao) => ExecutarAsync<object?>(banco =>
    {
        operacao(banco);
        return null;
    });

    private async Task<T> ExecutarAsync<T>(Func<SQLiteConnection, T> operacao)
    {
        await _fila.WaitAsync().ConfigureAwait(false);
        try
        {
            return await Task.Run(() =>
            {
                Directory.CreateDirectory(Path.GetDirectoryName(_caminhoBanco)!);
                using var banco = new SQLiteConnection(_caminhoBanco,
                    SQLiteOpenFlags.ReadWrite | SQLiteOpenFlags.Create | SQLiteOpenFlags.FullMutex)
                {
                    BusyTimeout = TimeSpan.FromSeconds(5)
                };

                // O SQLite aplica esta configuração por conexão, não ao arquivo, por isso ela é repetida aqui.
                banco.Execute("PRAGMA foreign_keys = ON");

                // Cria ou migra o esquema apenas na primeira operação desta instância.
                if (!_esquemaPronto)
                {
                    EsquemaBanco.Inicializar(banco);
                    _esquemaPronto = true;
                }

                return operacao(banco);
            }).ConfigureAwait(false);
        }
        finally
        {
            _fila.Release();
        }
    }

    // Devolve o texto sem espaços nas pontas ou lança a mensagem quando ele está vazio.
    private static string Preencher(string? texto, string mensagem)
    {
        if (string.IsNullOrWhiteSpace(texto))
            throw new RegraNegocioException(mensagem);

        return texto.Trim();
    }

    // Id 0 indica registro novo; caso contrário, atualiza e avisa se o registro foi excluído nesse meio-tempo.
    private static void Gravar(SQLiteConnection banco, object item, int id, string mensagem)
    {
        if (id == 0)
            banco.Insert(item);
        else if (banco.Update(item) == 0)
            throw new RegraNegocioException(mensagem);
    }

    private static void ExigirCampeonato(SQLiteConnection banco, int campeonatoId)
    {
        if (banco.Find<Campeonato>(campeonatoId) is null)
            throw new RegraNegocioException("O campeonato selecionado não existe mais.");
    }

    private static List<Equipe> LerEquipes(SQLiteConnection banco, int campeonatoId) =>
        banco.Table<Equipe>().Where(item => item.CampeonatoId == campeonatoId).ToList()
            .OrderBy(item => item.Nome, Busca.ComparadorNomes).ThenBy(item => item.Id).ToList();

    private static List<Partida> LerPartidas(SQLiteConnection banco, int campeonatoId) =>
        banco.Table<Partida>().Where(item => item.CampeonatoId == campeonatoId)
            .OrderBy(item => item.DataHora).ThenBy(item => item.Id).ToList();

    private static bool EquipeTemPartida(SQLiteConnection banco, int equipeId) =>
        banco.Table<Partida>()
            .Where(item => item.MandanteId == equipeId || item.VisitanteId == equipeId).Count() != 0;
}

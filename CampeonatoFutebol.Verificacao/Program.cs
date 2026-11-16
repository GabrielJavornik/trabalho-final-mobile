using CampeonatoFutebol.Core.Data;
using CampeonatoFutebol.Core.Models;
using CampeonatoFutebol.Core.Services;
using SQLite;

var caminhoBanco = Path.Combine(Path.GetTempPath(), $"campeonato-verificacao-{Guid.NewGuid():N}.db3");
var caminhoBancoLegado = Path.ChangeExtension(caminhoBanco, ".legado.db3");
var caminhoBancoV1 = Path.ChangeExtension(caminhoBanco, ".v1.db3");
try
{
    await VerificarFluxoAsync(caminhoBanco);
    await VerificarMigracaoAsync(caminhoBancoLegado);
    await VerificarMigracaoEscudosAsync(caminhoBancoV1);
    VerificarDesempates();
    Console.WriteLine("Todas as verificações automatizadas passaram.");
    return 0;
}
catch (Exception erro)
{
    Console.Error.WriteLine(erro);
    return 1;
}
finally
{
    File.Delete(caminhoBanco);
    File.Delete(caminhoBancoLegado);
    File.Delete(caminhoBancoV1);
}

static async Task VerificarFluxoAsync(string caminhoBanco)
{
    var repositorio = new CampeonatoRepositorio(caminhoBanco);
    Exigir((await repositorio.ListarCampeonatosAsync()).Count == 0, "O banco abre vazio.");
    using (var banco = new SQLiteConnection(caminhoBanco))
    {
        Exigir(banco.ExecuteScalar<int>(
            "SELECT COUNT(*) FROM pragma_table_info('Campeonatos') WHERE name = 'Demonstracao'") == 0,
            "Um banco novo não tem marcador de demonstração.");
    }
    await ExigirRegraAsync(
        () => repositorio.SalvarCampeonatoAsync(new Campeonato { Nome = "   " }), "nome do campeonato");

    var campeonato = new Campeonato { Nome = "Copa das Flores", Descricao = "Pontos corridos" };
    await repositorio.SalvarCampeonatoAsync(campeonato);
    var outro = new Campeonato { Nome = "Outra liga" };
    await repositorio.SalvarCampeonatoAsync(outro);
    campeonato.Nome = "Copa Verificação";
    campeonato.Descricao = "Campeonato fictício de testes";
    campeonato.Ativo = false;
    await repositorio.SalvarCampeonatoAsync(campeonato);
    var editado = (await repositorio.ListarCampeonatosAsync()).Single(item => item.Id == campeonato.Id);
    Exigir(editado.Nome == campeonato.Nome && editado.Descricao == campeonato.Descricao && !editado.Ativo,
        "O campeonato foi editado com nome, descrição e situação.");
    Console.WriteLine("OK  Cadastro, consulta e edição de campeonatos.");

    var aurora = new Equipe { CampeonatoId = campeonato.Id, Nome = "Aurora" };
    var estrela = new Equipe { CampeonatoId = campeonato.Id, Nome = "Estrela do Vale" };
    var uniao = new Equipe { CampeonatoId = campeonato.Id, Nome = "União da Serra" };
    var equipeDeFora = new Equipe { CampeonatoId = outro.Id, Nome = "Visitantes da Praia" };
    foreach (var equipe in new[] { aurora, estrela, uniao, equipeDeFora })
        await repositorio.SalvarEquipeAsync(equipe);

    aurora.Nome = "Aurora FC";
    await repositorio.SalvarEquipeAsync(aurora);
    var equipes = await repositorio.ListarEquipesAsync(campeonato.Id);
    Exigir(equipes.Count == 3 && equipes.All(item => item.Escudo == Equipe.EscudoPadrao) &&
        equipes.Any(item => item.Nome == aurora.Nome), "Equipes são listadas por campeonato e usam escudo padrão.");
    Exigir(Busca.PorNome(editado.Nome, " verificacao ") && Busca.PorNome(uniao.Nome, "uniao") &&
        !Busca.PorNome(aurora.Nome, "vale") && Busca.PorNome(estrela.Nome, "VALE"),
        "A busca acha nomes de campeonatos, equipes e participantes com maiúsculas e acentos distintos.");
    Console.WriteLine("OK  Cadastro, consulta e edição de equipes, escudo padrão e busca por nome.");
    await VerificarEscudoPersonalizadoAsync(caminhoBanco, uniao);

    var partida = new Partida
    {
        CampeonatoId = campeonato.Id, MandanteId = aurora.Id, VisitanteId = aurora.Id,
        DataHora = new DateTime(2026, 11, 14, 16, 30, 0), Local = "Arena da Serra"
    };
    await ExigirRegraAsync(() => repositorio.SalvarPartidaAsync(partida), "devem ser diferentes");
    partida.VisitanteId = equipeDeFora.Id;
    await ExigirRegraAsync(() => repositorio.SalvarPartidaAsync(partida), "pertencer a este campeonato");
    partida.VisitanteId = estrela.Id;
    await repositorio.SalvarPartidaAsync(partida);
    var agendada = (await repositorio.ListarPartidasAsync(campeonato.Id)).Single();
    Exigir(!agendada.Finalizada && agendada.GolsMandante is null && agendada.GolsVisitante is null &&
        agendada.DataHora == partida.DataHora && agendada.Local == partida.Local, "A partida foi agendada sem placar.");
    Exigir((await ClassificarAsync()).All(linha => linha.Jogos == 0 && linha.Pontos == 0),
        "Partidas agendadas não alteram a classificação.");

    await ExigirRegraAsync(() => repositorio.ExcluirEquipeAsync(aurora.Id), "vinculada a uma partida");
    await ExigirRegraAsync(() => repositorio.ExcluirCampeonatoAsync(campeonato.Id), "tem equipes ou partidas");
    aurora.CampeonatoId = outro.Id;
    await ExigirRegraAsync(() => repositorio.SalvarEquipeAsync(aurora), "não pode mudar de campeonato");
    aurora.CampeonatoId = campeonato.Id;
    VerificarProtecoesSqlite(caminhoBanco, partida, equipeDeFora.Id);
    Console.WriteLine("OK  Agendamento sem placar e proteção dos vínculos e placares, inclusive no SQLite.");

    partida.Finalizada = true;
    await ExigirRegraAsync(() => repositorio.SalvarPartidaAsync(partida), "número inteiro");
    partida.GolsMandante = -1;
    partida.GolsVisitante = 0;
    await ExigirRegraAsync(() => repositorio.SalvarPartidaAsync(partida), "número inteiro");

    await RegistrarAsync(2, 1);
    var vitoria = await ClassificarAsync();
    Exigir(vitoria[0] is { Posicao: 1, Jogos: 1, Vitorias: 1, Empates: 0, Derrotas: 0,
        GolsMarcados: 2, GolsSofridos: 1, SaldoGols: 1, Pontos: 3 } && vitoria[0].Equipe.Id == aurora.Id,
        "Aurora recebe três pontos e as estatísticas corretas pela vitória por 2 a 1.");
    Exigir(Linha(vitoria, estrela) is { Jogos: 1, Derrotas: 1, GolsMarcados: 1, GolsSofridos: 2,
        SaldoGols: -1, Pontos: 0 } && Linha(vitoria, uniao).Jogos == 0,
        "A equipe derrotada não pontua e a equipe sem jogos aparece.");

    await RegistrarAsync(1, 1);
    var empate = await ClassificarAsync();
    Exigir(Linha(empate, aurora) is { Jogos: 1, Empates: 1, Vitorias: 0, Pontos: 1, SaldoGols: 0 } &&
        Linha(empate, estrela) is { Jogos: 1, Empates: 1, Derrotas: 0, Pontos: 1, SaldoGols: 0 },
        "A correção para 1 a 1 substitui a vitória por um ponto para cada equipe.");

    await RegistrarAsync(0, 0);
    repositorio = new CampeonatoRepositorio(caminhoBanco);
    var persistida = (await repositorio.ListarPartidasAsync(campeonato.Id)).Single();
    var empateSemGols = await ClassificarAsync();
    Exigir(persistida is { Finalizada: true, GolsMandante: 0, GolsVisitante: 0 } &&
        empateSemGols.Take(2).All(linha => linha is { Jogos: 1, Pontos: 1, GolsMarcados: 0 }),
        "O empate por 0 a 0 é válido e persiste ao reabrir o banco.");
    Console.WriteLine("OK  Vitória de 2 a 1, correção para 1 a 1, empate de 0 a 0 e persistência.");

    partida.Finalizada = false;
    await repositorio.SalvarPartidaAsync(partida);
    Exigir((await repositorio.ListarPartidasAsync(campeonato.Id)).Single() is
        { Finalizada: false, GolsMandante: null, GolsVisitante: null } &&
        (await ClassificarAsync()).All(linha => linha.Jogos == 0 && linha.Pontos == 0),
        "Voltar para agendada zera os efeitos do resultado.");
    await RegistrarAsync(2, 1);
    await repositorio.ExcluirPartidaAsync(partida.Id);
    Exigir((await repositorio.ListarPartidasAsync(campeonato.Id)).Count == 0 &&
        (await ClassificarAsync()).All(linha => linha.Jogos == 0 && linha.Pontos == 0),
        "Excluir o resultado recalcula a classificação.");

    foreach (var equipe in equipes)
        await repositorio.ExcluirEquipeAsync(equipe.Id);

    await repositorio.ExcluirCampeonatoAsync(campeonato.Id);
    Exigir((await repositorio.ListarEquipesAsync(campeonato.Id)).Count == 0 &&
        (await repositorio.ListarCampeonatosAsync()).Single().Id == outro.Id,
        "As exclusões removem só o campeonato e seus registros selecionados.");
    Console.WriteLine("OK  Retorno para agendada, efeito da exclusão do resultado e exclusão nas três tabelas.");

    async Task<IReadOnlyList<LinhaClassificacao>> ClassificarAsync()
    {
        var (equipesAtuais, partidasAtuais) = await repositorio.CarregarDadosCampeonatoAsync(campeonato.Id);
        return ClassificacaoService.Calcular(equipesAtuais, partidasAtuais);
    }

    async Task RegistrarAsync(int mandante, int visitante)
    {
        partida.Finalizada = true;
        partida.GolsMandante = mandante;
        partida.GolsVisitante = visitante;
        await repositorio.SalvarPartidaAsync(partida);
    }
}

static async Task VerificarEscudoPersonalizadoAsync(string caminhoBanco, Equipe equipe)
{
    var imagem = CriarImagemDeTeste();
    equipe.EscudoPersonalizado = imagem;
    var repositorio = new CampeonatoRepositorio(caminhoBanco);
    await repositorio.SalvarEquipeAsync(equipe);

    repositorio = new CampeonatoRepositorio(caminhoBanco);
    var persistida = (await repositorio.ListarEquipesAsync(equipe.CampeonatoId)).Single(item => item.Id == equipe.Id);
    Exigir(persistida.EscudoPersonalizado is not null && persistida.EscudoPersonalizado.SequenceEqual(imagem),
        "O BLOB do escudo é preservado ao reabrir o banco.");
    persistida.Nome = "União com escudo personalizado";
    await repositorio.SalvarEquipeAsync(persistida);
    var (equipes, _) = await repositorio.CarregarDadosCampeonatoAsync(equipe.CampeonatoId);
    Exigir(equipes.Any(item => item.Id == equipe.Id && item.Nome == persistida.Nome &&
        item.EscudoPersonalizado is not null && item.EscudoPersonalizado.SequenceEqual(imagem)),
        "Editar o nome preserva o BLOB e a leitura do campeonato o devolve.");

    persistida.EscudoPersonalizado = [];
    await ExigirRegraAsync(() => repositorio.SalvarEquipeAsync(persistida), "está vazia");
    persistida.EscudoPersonalizado = new byte[Equipe.LimiteEscudoPersonalizadoBytes + 1];
    await ExigirRegraAsync(() => repositorio.SalvarEquipeAsync(persistida), "no máximo 2 MB");
    using (var banco = new SQLiteConnection(caminhoBanco))
    {
        ExigirRestricao(() => banco.Execute(
            "UPDATE Equipes SET EscudoPersonalizado = zeroblob(?) WHERE Id = ?",
            Equipe.LimiteEscudoPersonalizadoBytes + 1, equipe.Id));
    }

    persistida.EscudoPersonalizado = null;
    persistida.Escudo = "escudo_azul.png";
    await repositorio.SalvarEquipeAsync(persistida);
    var reaberto = new CampeonatoRepositorio(caminhoBanco);
    Exigir((await reaberto.ListarEquipesAsync(equipe.CampeonatoId)).Single(item => item.Id == equipe.Id) is
        { Escudo: "escudo_azul.png", EscudoPersonalizado: null },
        "Trocar o escudo personalizado por um modelo limpa o BLOB.");
    Console.WriteLine("OK  Persistência, edição, troca por modelo e limite do escudo personalizado.");
}

static async Task VerificarMigracaoAsync(string caminhoBanco)
{
    var repositorio = new CampeonatoRepositorio(caminhoBanco);
    const string nomeCompartilhado = "Copa de Demonstração";
    var real = new Campeonato { Nome = nomeCompartilhado, Descricao = "Torneio do bairro", Ativo = false };
    var demonstracao = new Campeonato { Nome = nomeCompartilhado };
    await repositorio.SalvarCampeonatoAsync(real);
    await repositorio.SalvarCampeonatoAsync(demonstracao);
    var resultadoReal = await CadastrarResultadoAsync(real.Id);
    await CadastrarResultadoAsync(demonstracao.Id);

    using (var banco = new SQLiteConnection(caminhoBanco))
    {
        // Reconstitui as colunas e a versão do banco anterior à primeira migração.
        banco.Execute("ALTER TABLE Equipes DROP COLUMN EscudoPersonalizado");
        banco.Execute("UPDATE Equipes SET Escudo = 'escudo_dourado.png' WHERE Id = ?", resultadoReal.MandanteId);
        banco.Execute("ALTER TABLE Campeonatos ADD COLUMN Demonstracao INTEGER CHECK (Demonstracao = 1)");
        banco.Execute("CREATE UNIQUE INDEX MarcadorLegado ON Campeonatos (Demonstracao)");
        banco.Execute("UPDATE Campeonatos SET Demonstracao = 1 WHERE Id = ?", demonstracao.Id);
        banco.Execute("PRAGMA user_version = 0");
    }

    repositorio = new CampeonatoRepositorio(caminhoBanco);
    var torneioPreservado = (await repositorio.ListarCampeonatosAsync()).Single();
    Exigir(torneioPreservado.Id == real.Id && torneioPreservado.Nome == nomeCompartilhado &&
        torneioPreservado.Descricao == real.Descricao && !torneioPreservado.Ativo,
        "O torneio legítimo de mesmo nome é preservado.");
    var (equipesReais, partidasReais) = await repositorio.CarregarDadosCampeonatoAsync(real.Id);
    var partidaPreservada = partidasReais.Single();
    Exigir(equipesReais.Count == 2 && partidaPreservada.Id == resultadoReal.Id &&
        partidaPreservada.MandanteId == resultadoReal.MandanteId &&
        partidaPreservada.VisitanteId == resultadoReal.VisitanteId &&
        partidaPreservada is { GolsMandante: 2, GolsVisitante: 1, Finalizada: true },
        "As equipes e o resultado do torneio legítimo são preservados.");
    Exigir(equipesReais.Single(item => item.Id == resultadoReal.MandanteId) is
        { Escudo: Equipe.EscudoPadrao, EscudoPersonalizado: null },
        "Migrar da versão 0 também substitui o escudo dourado pelo padrão.");
    var (equipesDemo, partidasDemo) = await repositorio.CarregarDadosCampeonatoAsync(demonstracao.Id);
    Exigir(equipesDemo.Count == 0 && partidasDemo.Count == 0, "Os vínculos da demonstração são removidos.");

    using (var banco = new SQLiteConnection(caminhoBanco))
    {
        Exigir(banco.ExecuteScalar<int>("PRAGMA user_version") == 2, "A versão da migração é registrada.");
        Exigir(banco.ExecuteScalar<int>("SELECT COUNT(*) FROM pragma_foreign_key_check") == 0,
            "As chaves estrangeiras permanecem válidas após a migração.");
    }

    var novo = new Campeonato { Nome = "Taça Municipal" };
    repositorio = new CampeonatoRepositorio(caminhoBanco);
    await repositorio.SalvarCampeonatoAsync(novo);
    Exigir((await repositorio.ListarCampeonatosAsync()).Select(item => item.Id).ToHashSet()
        .SetEquals(new[] { real.Id, novo.Id }), "Reabrir a base preserva o torneio e permite cadastrar outros.");
    Console.WriteLine("OK  Migração da demonstração antiga preserva torneios reais, equipes e resultados.");

    async Task<Partida> CadastrarResultadoAsync(int campeonatoId)
    {
        var mandante = new Equipe { CampeonatoId = campeonatoId, Nome = "Mandante" };
        var visitante = new Equipe { CampeonatoId = campeonatoId, Nome = "Visitante" };
        await repositorio.SalvarEquipeAsync(mandante);
        await repositorio.SalvarEquipeAsync(visitante);
        var partida = new Partida
        {
            CampeonatoId = campeonatoId, MandanteId = mandante.Id, VisitanteId = visitante.Id,
            Local = "Campo Municipal", Finalizada = true, GolsMandante = 2, GolsVisitante = 1
        };
        await repositorio.SalvarPartidaAsync(partida);
        return partida;
    }
}

static async Task VerificarMigracaoEscudosAsync(string caminhoBanco)
{
    var repositorio = new CampeonatoRepositorio(caminhoBanco);
    var campeonato = new Campeonato { Nome = "Torneio com escudos" };
    await repositorio.SalvarCampeonatoAsync(campeonato);
    var dourado = new Equipe { CampeonatoId = campeonato.Id, Nome = "Águias", Escudo = "escudo_dourado.png" };
    var vermelho = new Equipe { CampeonatoId = campeonato.Id, Nome = "Raposas", Escudo = "escudo_vermelho.png" };
    await repositorio.SalvarEquipeAsync(dourado);
    await repositorio.SalvarEquipeAsync(vermelho);
    using (var banco = new SQLiteConnection(caminhoBanco))
    {
        banco.Execute("ALTER TABLE Equipes DROP COLUMN EscudoPersonalizado");
        banco.Execute("PRAGMA user_version = 1");
    }

    repositorio = new CampeonatoRepositorio(caminhoBanco);
    var equipes = await repositorio.ListarEquipesAsync(campeonato.Id);
    Exigir(equipes.Single(item => item.Id == dourado.Id) is
        { Escudo: Equipe.EscudoPadrao, EscudoPersonalizado: null } &&
        equipes.Single(item => item.Id == vermelho.Id) is
        { Escudo: "escudo_vermelho.png", EscudoPersonalizado: null },
        "A versão 1 ganha a coluna e só substitui o modelo dourado.");

    var imagem = CriarImagemDeTeste();
    using (var banco = new SQLiteConnection(caminhoBanco))
    {
        banco.Execute("UPDATE Equipes SET Escudo = ?, EscudoPersonalizado = ? WHERE Id = ?",
            "escudo_dourado.png", imagem, dourado.Id);
        banco.Execute("PRAGMA user_version = 1");
    }

    repositorio = new CampeonatoRepositorio(caminhoBanco);
    var preservada = (await repositorio.ListarEquipesAsync(campeonato.Id)).Single(item => item.Id == dourado.Id);
    Exigir(preservada.Escudo == Equipe.EscudoPadrao && preservada.EscudoPersonalizado is not null &&
        preservada.EscudoPersonalizado.SequenceEqual(imagem),
        "Se a coluna já existia, remover o modelo dourado mantém o BLOB.");
    Console.WriteLine("OK  Migração de escudos da versão 1, com preservação dos outros modelos e de BLOBs.");
}

static byte[] CriarImagemDeTeste() => Convert.FromBase64String(
    "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAQAAAC1HAwCAAAAC0lEQVR42mP8/x8AAwMCAO+JHGcAAAAASUVORK5CYII=");

static void VerificarProtecoesSqlite(string caminhoBanco, Partida partida, int equipeDeFora)
{
    using var banco = new SQLiteConnection(caminhoBanco);
    banco.Execute("PRAGMA foreign_keys = ON");
    ExigirRestricao(() => banco.Execute("DELETE FROM Equipes WHERE Id = ?", partida.MandanteId));
    ExigirRestricao(() => banco.Execute("UPDATE Partidas SET VisitanteId = ? WHERE Id = ?", equipeDeFora, partida.Id));
    ExigirRestricao(() => banco.Execute("UPDATE Partidas SET VisitanteId = MandanteId WHERE Id = ?", partida.Id));
    ExigirRestricao(() => banco.Execute("UPDATE Partidas SET GolsMandante = 4 WHERE Id = ?", partida.Id));
    ExigirRestricao(() => banco.Execute("UPDATE Partidas SET Finalizada = 1 WHERE Id = ?", partida.Id));
    ExigirRestricao(() => banco.Execute(
        "UPDATE Partidas SET Finalizada = 1, GolsMandante = 1.5, GolsVisitante = 1 WHERE Id = ?", partida.Id));
}

static void VerificarDesempates()
{
    var nomes = new[] { "Aroeira", "Bambuzal", "Cedro", "Dália", "Eucalipto", "Águas", "Zimbro", "Ipê" };
    var equipes = nomes.Select((nome, i) => new Equipe { Id = i + 1, CampeonatoId = 1, Nome = nome });
    var partidas = new[] { Resultado(1, 8, 3, 2), Resultado(2, 8, 2, 1), Resultado(3, 8, 2, 0),
        Resultado(4, 8, 2, 1), Resultado(5, 8, 0, 0), Resultado(5, 7, 0, 0) };
    var linhas = ClassificacaoService.Calcular(equipes, partidas);

    Exigir(linhas.Select(linha => linha.Equipe.Nome).SequenceEqual(
        new[] { "Cedro", "Aroeira", "Bambuzal", "Dália", "Eucalipto", "Zimbro", "Ipê", "Águas" }),
        "A ordem usa pontos, saldo, gols e nome.");
    var semJogos = ClassificacaoService.Calcular(equipes, Array.Empty<Partida>());
    Exigir(semJogos[0].Equipe.Nome == "Águas" && semJogos[^1].Equipe.Nome == "Zimbro",
        "Equipes sem jogos aparecem em ordem alfabética português do Brasil.");
    Console.WriteLine("OK  Pontos, saldo de gols, gols marcados e ordenação alfabética.");

    static Partida Resultado(int mandante, int visitante, int golsMandante, int golsVisitante) => new()
    {
        CampeonatoId = 1, MandanteId = mandante, VisitanteId = visitante,
        Finalizada = true, GolsMandante = golsMandante, GolsVisitante = golsVisitante
    };
}

static LinhaClassificacao Linha(IEnumerable<LinhaClassificacao> linhas, Equipe equipe) =>
    linhas.Single(linha => linha.Equipe.Id == equipe.Id);

static async Task ExigirRegraAsync(Func<Task> acao, string trechoDaMensagem)
{
    try
    {
        await acao();
    }
    catch (RegraNegocioException erro) when (erro.Message.Contains(trechoDaMensagem, StringComparison.OrdinalIgnoreCase))
    {
        return;
    }

    throw new InvalidOperationException($"Esperava erro de validação contendo «{trechoDaMensagem}».");
}

static void ExigirRestricao(Action acao)
{
    try
    {
        acao();
    }
    catch (SQLiteException erro) when (erro.Result == SQLite3.Result.Constraint)
    {
        return;
    }

    throw new InvalidOperationException("O SQLite deveria rejeitar a operação inválida.");
}

static void Exigir(bool passou, string mensagem)
{
    if (!passou)
        throw new InvalidOperationException(mensagem);
}

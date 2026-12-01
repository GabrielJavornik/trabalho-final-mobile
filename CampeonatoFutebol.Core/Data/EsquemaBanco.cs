using CampeonatoFutebol.Core.Models;
using SQLite;

namespace CampeonatoFutebol.Core.Data;

/// <summary>
/// Cria e migra o esquema do banco. A versão fica gravada em <c>PRAGMA user_version</c>:
/// 0 = banco novo ou legado, 1 = tabelas criadas, 2 = suporte a escudo personalizado.
/// </summary>
internal static class EsquemaBanco
{
    public static void Inicializar(SQLiteConnection banco)
    {
        // Reserva a escrita antes de ler a versão, para que duas instâncias do app não migrem ao mesmo tempo.
        banco.Execute("BEGIN IMMEDIATE");
        try
        {
            var versao = banco.ExecuteScalar<int>("PRAGMA user_version");
            if (versao == 0)
            {
                CriarTabelas(banco);
                RemoverDemonstracaoLegada(banco);
            }

            if (versao <= 1)
            {
                MigrarEscudos(banco);
                banco.Execute("PRAGMA user_version = 2");
            }

            banco.Execute("COMMIT");
        }
        catch
        {
            banco.Execute("ROLLBACK");
            throw;
        }
    }

    private static void CriarTabelas(SQLiteConnection banco)
    {
        banco.Execute("""
            CREATE TABLE IF NOT EXISTS Campeonatos (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                Nome TEXT NOT NULL CHECK (length(trim(Nome)) > 0),
                Descricao TEXT NOT NULL,
                Ativo INTEGER NOT NULL CHECK (Ativo IN (0, 1))
            )
            """);
        banco.Execute("""
            CREATE TABLE IF NOT EXISTS Equipes (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                CampeonatoId INTEGER NOT NULL,
                Nome TEXT NOT NULL CHECK (length(trim(Nome)) > 0),
                Escudo TEXT NOT NULL CHECK (length(trim(Escudo)) > 0),
                UNIQUE (Id, CampeonatoId),
                FOREIGN KEY (CampeonatoId) REFERENCES Campeonatos (Id) ON DELETE RESTRICT
            )
            """);
        banco.Execute("""
            CREATE TABLE IF NOT EXISTS Partidas (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                CampeonatoId INTEGER NOT NULL,
                MandanteId INTEGER NOT NULL,
                VisitanteId INTEGER NOT NULL,
                DataHora INTEGER NOT NULL,
                Local TEXT NOT NULL CHECK (length(trim(Local)) > 0),
                GolsMandante INTEGER,
                GolsVisitante INTEGER,
                Finalizada INTEGER NOT NULL CHECK (Finalizada IN (0, 1)),
                CHECK (MandanteId <> VisitanteId),
                CHECK (
                    (Finalizada = 0 AND GolsMandante IS NULL AND GolsVisitante IS NULL)
                    OR (Finalizada = 1
                        AND typeof(GolsMandante) = 'integer'
                        AND typeof(GolsVisitante) = 'integer'
                        AND GolsMandante BETWEEN 0 AND 2147483647
                        AND GolsVisitante BETWEEN 0 AND 2147483647)
                ),
                FOREIGN KEY (CampeonatoId) REFERENCES Campeonatos (Id) ON DELETE RESTRICT,
                FOREIGN KEY (MandanteId, CampeonatoId) REFERENCES Equipes (Id, CampeonatoId) ON DELETE RESTRICT,
                FOREIGN KEY (VisitanteId, CampeonatoId) REFERENCES Equipes (Id, CampeonatoId) ON DELETE RESTRICT
            )
            """);
        banco.Execute("CREATE INDEX IF NOT EXISTS IX_Equipes_Campeonato ON Equipes (CampeonatoId)");
        banco.Execute("CREATE INDEX IF NOT EXISTS IX_Partidas_Campeonato_Data ON Partidas (CampeonatoId, DataHora)");
        banco.Execute("CREATE INDEX IF NOT EXISTS IX_Partidas_Mandante ON Partidas (MandanteId, CampeonatoId)");
        banco.Execute("CREATE INDEX IF NOT EXISTS IX_Partidas_Visitante ON Partidas (VisitanteId, CampeonatoId)");
    }

    // Versões antigas criavam um campeonato de exemplo marcado na coluna Demonstracao; ele e seus vínculos são removidos.
    private static void RemoverDemonstracaoLegada(SQLiteConnection banco)
    {
        if (!ColunaExiste(banco, "Campeonatos", "Demonstracao"))
            return;

        banco.Execute("DELETE FROM Partidas WHERE CampeonatoId IN (SELECT Id FROM Campeonatos WHERE Demonstracao = 1)");
        banco.Execute("DELETE FROM Equipes WHERE CampeonatoId IN (SELECT Id FROM Campeonatos WHERE Demonstracao = 1)");
        banco.Execute("DELETE FROM Campeonatos WHERE Demonstracao = 1");
    }

    private static void MigrarEscudos(SQLiteConnection banco)
    {
        if (!ColunaExiste(banco, "Equipes", "EscudoPersonalizado"))
        {
            banco.Execute($"""
                ALTER TABLE Equipes ADD COLUMN EscudoPersonalizado BLOB
                CHECK (
                    EscudoPersonalizado IS NULL
                    OR (typeof(EscudoPersonalizado) = 'blob'
                        AND length(EscudoPersonalizado) BETWEEN 1 AND {Equipe.LimiteEscudoPersonalizadoBytes})
                )
                """);
        }

        // O modelo "Dourado" deixou de existir; as equipes que o usavam passam para o escudo padrão.
        banco.Execute("UPDATE Equipes SET Escudo = ? WHERE Escudo = ?", Equipe.EscudoPadrao, "escudo_dourado.png");
    }

    private static bool ColunaExiste(SQLiteConnection banco, string tabela, string coluna) =>
        banco.ExecuteScalar<int>("SELECT COUNT(*) FROM pragma_table_info(?) WHERE name = ?", tabela, coluna) != 0;
}

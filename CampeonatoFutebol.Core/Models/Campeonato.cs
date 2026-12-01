using SQLite;

namespace CampeonatoFutebol.Core.Models;

/// <summary>Campeonato de pontos corridos.</summary>
[Table("Campeonatos")]
public sealed class Campeonato
{
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }

    public string Nome { get; set; } = "";
    public string Descricao { get; set; } = "";
    public bool Ativo { get; set; } = true;
}

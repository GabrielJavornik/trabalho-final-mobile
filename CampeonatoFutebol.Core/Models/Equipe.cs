using SQLite;

namespace CampeonatoFutebol.Core.Models;

[Table("Equipes")]
public sealed class Equipe
{
    public const string EscudoPadrao = "escudo_padrao.png";
    public const int LimiteEscudoPersonalizadoBytes = 2 * 1024 * 1024;

    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }

    public int CampeonatoId { get; set; }
    public string Nome { get; set; } = "";
    public string Escudo { get; set; } = EscudoPadrao;
    public byte[]? EscudoPersonalizado { get; set; }
}

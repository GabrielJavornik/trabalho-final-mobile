using SQLite;

namespace CampeonatoFutebol.Core.Models;

[Table("Partidas")]
public sealed class Partida
{
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }

    public int CampeonatoId { get; set; }
    public int MandanteId { get; set; }
    public int VisitanteId { get; set; }
    public DateTime DataHora { get; set; } = DateTime.Now;
    public string Local { get; set; } = "";
    public int? GolsMandante { get; set; }
    public int? GolsVisitante { get; set; }
    public bool Finalizada { get; set; }
}

using SQLite;

namespace CampeonatoFutebol.Core.Models;

/// <summary>Equipe inscrita em um campeonato.</summary>
[Table("Equipes")]
public sealed class Equipe
{
    public const string EscudoPadrao = "escudo_padrao.png";
    public const int LimiteEscudoPersonalizadoBytes = 2 * 1024 * 1024;

    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }

    public int CampeonatoId { get; set; }
    public string Nome { get; set; } = "";
    /// <summary>Arquivo do modelo de escudo incluído no app.</summary>
    public string Escudo { get; set; } = EscudoPadrao;

    /// <summary>Imagem PNG ou JPEG importada pelo usuário; quando existe, tem prioridade sobre <see cref="Escudo"/>.</summary>
    public byte[]? EscudoPersonalizado { get; set; }
}

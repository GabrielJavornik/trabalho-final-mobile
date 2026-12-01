using CampeonatoFutebol.Core.Models;
using CampeonatoFutebol.ViewModels;

namespace CampeonatoFutebol.UI;

public static class EscudosBrasileirao
{
    // Modelos genéricos nas cores dos clubes da Série A de 2026 (não são os escudos oficiais).
    public static IReadOnlyList<OpcaoEscudo> Opcoes { get; } = Array.AsReadOnly<OpcaoEscudo>(
    [
        new("Verde (padrão)", Equipe.EscudoPadrao),
        new("Athletico-PR", "escudo_athletico_pr.png"),
        new("Atlético-MG", "escudo_atletico_mg.png"),
        new("Bahia", "escudo_bahia.png"),
        new("Botafogo", "escudo_botafogo.png"),
        new("Chapecoense", "escudo_chapecoense.png"),
        new("Corinthians", "escudo_corinthians.png"),
        new("Coritiba", "escudo_coritiba.png"),
        new("Cruzeiro", "escudo_cruzeiro.png"),
        new("Flamengo", "escudo_flamengo.png"),
        new("Fluminense", "escudo_fluminense.png"),
        new("Grêmio", "escudo_gremio.png"),
        new("Internacional", "escudo_internacional.png"),
        new("Mirassol", "escudo_mirassol.png"),
        new("Palmeiras", "escudo_palmeiras.png"),
        new("Red Bull Bragantino", "escudo_bragantino.png"),
        new("Remo", "escudo_remo.png"),
        new("Santos", "escudo_santos.png"),
        new("São Paulo", "escudo_sao_paulo.png"),
        new("Vasco da Gama", "escudo_vasco.png"),
        new("Vitória", "escudo_vitoria.png")
    ]);
}

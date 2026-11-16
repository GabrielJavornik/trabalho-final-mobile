using CampeonatoFutebol.Core.Data;
using CampeonatoFutebol.Core.Models;
using CampeonatoFutebol.ViewModels;

namespace CampeonatoFutebol.Views;

public partial class PartidaFormularioPage : ContentPage
{
    public PartidaFormularioPage(int campeonatoId, List<Equipe> equipes, Partida? item,
        CampeonatoRepositorio repositorio, Func<string, Task> aoSalvar)
    {
        InitializeComponent();
        BindingContext = new PartidaFormularioViewModel(this, repositorio, campeonatoId, equipes, item, aoSalvar);
    }
}

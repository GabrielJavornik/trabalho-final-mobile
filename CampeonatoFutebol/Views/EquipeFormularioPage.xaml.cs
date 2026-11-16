using CampeonatoFutebol.Core.Data;
using CampeonatoFutebol.Core.Models;
using CampeonatoFutebol.ViewModels;

namespace CampeonatoFutebol.Views;

public partial class EquipeFormularioPage : ContentPage
{
    public EquipeFormularioPage(int campeonatoId, Equipe? item, CampeonatoRepositorio repositorio, Func<string, Task> aoSalvar)
    {
        InitializeComponent();
        BindingContext = new EquipeFormularioViewModel(this, repositorio, campeonatoId, item, aoSalvar);
    }
}

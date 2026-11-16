using CampeonatoFutebol.Core.Data;
using CampeonatoFutebol.Core.Models;
using CampeonatoFutebol.ViewModels;

namespace CampeonatoFutebol.Views;

public partial class CampeonatoFormularioPage : ContentPage
{
    public CampeonatoFormularioPage(Campeonato item, CampeonatoRepositorio repositorio, Func<string, Task> aoSalvar)
    {
        InitializeComponent();
        BindingContext = new CampeonatoFormularioViewModel(this, repositorio, item, aoSalvar);
    }
}

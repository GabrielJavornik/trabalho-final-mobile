using CampeonatoFutebol.Core.Data;
using CampeonatoFutebol.Core.Models;
using CampeonatoFutebol.UI;

namespace CampeonatoFutebol.Views;

public partial class CampeonatoTabsPage : TabbedPage
{
    public CampeonatoTabsPage(Campeonato campeonato, CampeonatoRepositorio repositorio, IToastService toast)
    {
        InitializeComponent();
        Title = campeonato.Nome;
        Children.Add(new EquipesPage(campeonato.Id, repositorio, toast));
        Children.Add(new PartidasPage(campeonato.Id, repositorio, toast));
        Children.Add(new ClassificacaoPage(campeonato.Id, repositorio));
    }
}

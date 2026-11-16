namespace CampeonatoFutebol.UI;

public interface IToastService
{
    Task ShowAsync(Page page, string message);
}

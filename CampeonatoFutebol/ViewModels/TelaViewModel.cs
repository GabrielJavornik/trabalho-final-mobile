using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Windows.Input;
using CampeonatoFutebol.Core.Services;

namespace CampeonatoFutebol.ViewModels;

/// <summary>
/// Base das ViewModels: notificação de propriedades e execução de comandos com
/// indicador de ocupado e tratamento de erros.
/// </summary>
public abstract class TelaViewModel : INotifyPropertyChanged
{
    private readonly Page pagina;
    private bool ocupado;

    protected TelaViewModel(Page pagina) => this.pagina = pagina;

    public event PropertyChangedEventHandler? PropertyChanged;

    public bool Ocupado
    {
        get => ocupado;
        private set => Alterar(ref ocupado, value);
    }

    // Atualiza o campo e notifica a interface só quando o valor mudou.
    protected bool Alterar<T>(ref T campo, T valor, [CallerMemberName] string nome = "")
    {
        if (EqualityComparer<T>.Default.Equals(campo, valor))
            return false;

        campo = valor;
        Notificar(nome);
        return true;
    }

    protected void Notificar([CallerMemberName] string nome = "") =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nome));

    protected ICommand Comando(Func<Task> acao) => new Command(async () => await ExecutarAsync(acao));

    protected Task AvisarAsync(string mensagem) => pagina.DisplayAlertAsync("Atenção", mensagem, "OK");

    // Ignora novos toques enquanto uma ação está em andamento. Erros de regra de negócio
    // são mostrados ao usuário; os demais vão para o log com uma mensagem genérica.
    protected async Task ExecutarAsync(Func<Task> acao)
    {
        if (Ocupado)
            return;

        Ocupado = true;
        try
        {
            await acao();
        }
        catch (RegraNegocioException erro)
        {
            await AvisarAsync(erro.Message);
        }
        catch (Exception erro)
        {
            Debug.WriteLine(erro);
            await pagina.DisplayAlertAsync("Não foi possível concluir",
                "Ocorreu um erro ao acessar os dados. Tente novamente.", "OK");
        }
        finally
        {
            Ocupado = false;
        }
    }
}

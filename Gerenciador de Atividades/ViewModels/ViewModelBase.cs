using Wpf.Ui.Abstractions.Controls;

namespace Gerenciador_de_Atividades.ViewModels;

/// <summary>
/// Base dos ViewModels de página: recebe os eventos de navegação do WPF-UI.
/// </summary>
public abstract class ViewModelBase : ObservableObject, INavigationAware
{
    public virtual Task OnNavigatedToAsync()
    {
        AoEntrar();
        return Task.CompletedTask;
    }

    public virtual Task OnNavigatedFromAsync()
    {
        AoSair();
        return Task.CompletedTask;
    }

    /// <summary>Chamado sempre que a página é exibida.</summary>
    protected virtual void AoEntrar() { }

    /// <summary>Chamado quando o usuário sai da página.</summary>
    protected virtual void AoSair() { }
}

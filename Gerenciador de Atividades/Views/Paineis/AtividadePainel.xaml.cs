using System.Windows.Threading;
using Gerenciador_de_Atividades.Models;
using Gerenciador_de_Atividades.ViewModels;
using Wpf.Ui.Controls;

namespace Gerenciador_de_Atividades.Views.Paineis;

/// <summary>Painel lateral de criar/editar atividade (DataContext = AtividadeFormViewModel).</summary>
public partial class AtividadePainel
{
    public AtividadePainel()
    {
        InitializeComponent();
        DataContextChanged += (_, _) => FocarPrimeiroCampo();
    }

    private void FocarPrimeiroCampo()
    {
        if (DataContext is not AtividadeFormViewModel formulario)
        {
            return;
        }

        // Aguarda o painel aparecer para então focar o primeiro campo.
        Dispatcher.BeginInvoke(DispatcherPriority.Input, () =>
        {
            if (formulario.FocarTempoAoAbrir)
            {
                CampoTempo.Focus();
                CampoTempo.SelectAll();
            }
            else
            {
                CampoDescricao.Focus();
            }
        });
    }

    /// <summary>Esc com sugestões abertas fecha só a lista de sugestões, sem fechar o painel.</summary>
    private void AoPressionarTeclaNaDescricao(object sender, System.Windows.Input.KeyEventArgs e)
    {
        if (e.Key == System.Windows.Input.Key.Escape && CampoDescricao.IsSuggestionListOpen)
        {
            CampoDescricao.IsSuggestionListOpen = false;
            e.Handled = true;
        }
    }

    /// <summary>Ao sair da descrição, completa o código do card ("123 ..." → "FSL-123 – ...").</summary>
    private void AoSairDaDescricao(object sender, RoutedEventArgs e)
    {
        if (DataContext is AtividadeFormViewModel formulario && !CampoDescricao.IsKeyboardFocusWithin)
        {
            formulario.CompletarCodigoDaDescricao();
        }
    }

    private void AoEscolherSugestao(AutoSuggestBox sender, AutoSuggestBoxSuggestionChosenEventArgs args)
    {
        if (args.SelectedItem is Atividade anterior && DataContext is AtividadeFormViewModel formulario)
        {
            formulario.AplicarSugestao(anterior);
        }
    }
}

using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using Gerenciador_de_Atividades.Services;
using Gerenciador_de_Atividades.ViewModels.Pages;
using Wpf.Ui.Abstractions.Controls;

namespace Gerenciador_de_Atividades.Views.Pages;

public partial class RelatoriosPage : INavigableView<RelatoriosViewModel>
{
    public RelatoriosPage(RelatoriosViewModel viewModel)
    {
        ViewModel = viewModel;
        DataContext = this;

        InitializeComponent();
    }

    public RelatoriosViewModel ViewModel { get; }

    private void AoClicarDuasVezesNoProjeto(object sender, MouseButtonEventArgs e)
    {
        if (LinhaClicada(e) is { } linha)
        {
            ViewModel.AbrirProjetoCommand.Execute(linha);
        }
    }

    private void AoClicarDuasVezesNoTipo(object sender, MouseButtonEventArgs e)
    {
        if (LinhaClicada(e) is { } linha)
        {
            ViewModel.AbrirTipoCommand.Execute(linha);
        }
    }

    private static LinhaCategoriaViewModel? LinhaClicada(MouseButtonEventArgs e) =>
        (e.OriginalSource as FrameworkElement)?.DataContext as LinhaCategoriaViewModel
        ?? (e.OriginalSource as FrameworkContentElement)?.DataContext as LinhaCategoriaViewModel;

    private void AoClicarDuasVezesNaAtividade(object sender, MouseButtonEventArgs e)
    {
        var elemento = e.OriginalSource as DependencyObject;
        while (elemento is not null and not DataGridRow)
        {
            elemento = elemento is Visual ? VisualTreeHelper.GetParent(elemento) : LogicalTreeHelper.GetParent(elemento);
        }

        if (elemento is DataGridRow { Item: LinhaRelatorioAtividade linha })
        {
            ViewModel.AbrirAtividadeCommand.Execute(linha);
        }
    }
}

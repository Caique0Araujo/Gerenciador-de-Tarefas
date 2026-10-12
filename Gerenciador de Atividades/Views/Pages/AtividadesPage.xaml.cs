using System.ComponentModel;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;
using Gerenciador_de_Atividades.ViewModels.Pages;
using Wpf.Ui.Abstractions.Controls;

namespace Gerenciador_de_Atividades.Views.Pages;

public partial class AtividadesPage : INavigableView<AtividadesViewModel>
{
    public AtividadesPage(AtividadesViewModel viewModel)
    {
        ViewModel = viewModel;
        DataContext = this;

        InitializeComponent();

        ViewModel.RolarParaItem += item => Grade.ScrollIntoView(item);
        ViewModel.FocarBusca += () => BarraDeFiltros.FocarBusca();
        ViewModel.ObterSelecionadas = () => Grade.SelectedItems.OfType<AtividadeItemViewModel>().ToList();

        // A coluna Ciclo só aparece quando a listagem mostra mais de um ciclo ("Todos os ciclos").
        ViewModel.Filtros.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(ViewModel.Filtros.Ciclo))
            {
                AtualizarColunaCiclo();
            }
        };
        AtualizarColunaCiclo();
    }

    private void AtualizarColunaCiclo() =>
        ColunaCiclo.Visibility = ViewModel.Filtros.Ciclo?.Id is null ? Visibility.Visible : Visibility.Collapsed;

    public AtividadesViewModel ViewModel { get; }

    private void AoClicarDuasVezes(object sender, MouseButtonEventArgs e)
    {
        if (e.OriginalSource is DependencyObject origem && EncontrarAncestral<DataGridRow>(origem) is { Item: AtividadeItemViewModel item })
        {
            ViewModel.EditarCommand.Execute(item);
        }
    }

    private void AoPressionarTeclaNaGrade(object sender, KeyEventArgs e)
    {
        if (e.Key is Key.Enter or Key.F2 && Grade.SelectedItem is AtividadeItemViewModel item)
        {
            ViewModel.EditarCommand.Execute(item);
            e.Handled = true;
        }
        else if (e.Key == Key.Delete && ViewModel.ExcluirCommand.CanExecute(null))
        {
            ViewModel.ExcluirCommand.Execute(null);
            e.Handled = true;
        }
    }

    private void AoMudarSelecao(object sender, SelectionChangedEventArgs e) =>
        ViewModel.QuantidadeSelecionada = Grade.SelectedItems.Count;

    /// <summary>Ordena dentro de cada dia: o agrupamento por data (mais recente primeiro) é sempre mantido.</summary>
    private void AoOrdenar(object sender, DataGridSortingEventArgs e)
    {
        e.Handled = true;
        if (ViewModel.ItensView is not ListCollectionView visao || string.IsNullOrEmpty(e.Column.SortMemberPath))
        {
            return;
        }

        var direcao = e.Column.SortDirection == ListSortDirection.Ascending
            ? ListSortDirection.Descending
            : ListSortDirection.Ascending;

        using (visao.DeferRefresh())
        {
            visao.SortDescriptions.Clear();
            visao.SortDescriptions.Add(new SortDescription(nameof(AtividadeItemViewModel.Data), ListSortDirection.Descending));
            visao.SortDescriptions.Add(new SortDescription(e.Column.SortMemberPath, direcao));
        }

        foreach (var coluna in Grade.Columns)
        {
            coluna.SortDirection = null;
        }

        e.Column.SortDirection = direcao;
    }

    private static T? EncontrarAncestral<T>(DependencyObject? elemento)
        where T : DependencyObject
    {
        while (elemento is not null and not T)
        {
            elemento = elemento is Visual or System.Windows.Media.Media3D.Visual3D
                ? VisualTreeHelper.GetParent(elemento)
                : LogicalTreeHelper.GetParent(elemento);
        }

        return elemento as T;
    }
}

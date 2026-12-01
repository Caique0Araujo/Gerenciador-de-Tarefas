using System.ComponentModel;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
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
        // Seleção atual: a da grade (lista) ou a dos cartões (quadro Kanban, tarefa 40).
        ViewModel.ObterSelecionadas = () => ViewModel.ModoQuadro
            ? ViewModel.SelecionadasNoQuadro()
            : Grade.SelectedItems.OfType<AtividadeItemViewModel>().ToList();

        // A coluna Ciclo só aparece quando a listagem mostra mais de um ciclo ("Todos os ciclos").
        ViewModel.Filtros.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(ViewModel.Filtros.Ciclo))
            {
                AtualizarColunaCiclo();
            }
        };

        ViewModel.PropertyChanged += (_, e) =>
        {
            switch (e.PropertyName)
            {
                // A coluna "Tempo previsto" só aparece quando alguma atividade da listagem tem previsão.
                case nameof(ViewModel.TemPrevisto):
                    AtualizarColunaPrevisto();
                    break;

                // A coluna "Planilha" só aparece com o registro em planilhas ligado (tarefa 37).
                case nameof(ViewModel.MostrarColunaPlanilha):
                    AtualizarColunaPlanilha();
                    break;

                // Ao trocar entre lista e quadro, o teclado vai junto (atalhos da grade/do quadro).
                case nameof(ViewModel.ModoQuadro):
                    Dispatcher.BeginInvoke(DispatcherPriority.Loaded, () =>
                    {
                        if (ViewModel.ModoQuadro)
                        {
                            Quadro.Focus();
                        }
                        else
                        {
                            Grade.Focus();
                        }
                    });
                    break;

                // Nova visão = ordem manual de novo: limpa as setinhas de ordenação dos cabeçalhos.
                case nameof(ViewModel.ItensView):
                    foreach (var coluna in Grade.Columns)
                    {
                        coluna.SortDirection = null;
                    }

                    break;
            }
        };

        // Só mexe nas colunas com a grade carregada (ver AtualizarColunaCiclo) e garante larguras corretas ao exibir a página.
        Grade.Loaded += (_, _) =>
        {
            AtualizarColunaCiclo(forcar: true);
            AtualizarColunaPrevisto(forcar: true);
            AtualizarColunaPlanilha(forcar: true);
            RecalcularLarguras();
        };
    }

    /// <summary>Mostra/esconde a coluna "Planilha" (mesmo cuidado da coluna Ciclo: só com a grade carregada).</summary>
    private void AtualizarColunaPlanilha(bool forcar = false)
    {
        if (!Grade.IsLoaded)
        {
            return; // aplicado no Loaded
        }

        var visibilidade = ViewModel.MostrarColunaPlanilha ? Visibility.Visible : Visibility.Collapsed;
        if (ColunaPlanilha.Visibility == visibilidade && !forcar)
        {
            return;
        }

        ColunaPlanilha.Visibility = visibilidade;
        RecalcularLarguras();
    }

    /// <summary>Mostra/esconde a coluna "Tempo previsto" (mesmo cuidado da coluna Ciclo: só com a grade carregada).</summary>
    private void AtualizarColunaPrevisto(bool forcar = false)
    {
        if (!Grade.IsLoaded)
        {
            return; // aplicado no Loaded
        }

        var visibilidade = ViewModel.TemPrevisto ? Visibility.Visible : Visibility.Collapsed;
        if (ColunaPrevisto.Visibility == visibilidade && !forcar)
        {
            return;
        }

        ColunaPrevisto.Visibility = visibilidade;
        RecalcularLarguras();
    }

    /// <summary>
    /// Mostra/esconde a coluna Ciclo.
    /// Bug corrigido (tarefa 33): mudar a visibilidade de uma coluna ANTES de o DataGrid carregar
    /// (o filtro é preenchido ao navegar para a página, antes do Loaded) deixava as colunas de largura fixa com
    /// largura zero — só a Descrição aparecia até a grade recarregar. Agora a mudança espera o Loaded e,
    /// depois de aplicada, as larguras são recalculadas.
    /// </summary>
    private void AtualizarColunaCiclo(bool forcar = false)
    {
        if (!Grade.IsLoaded)
        {
            return; // aplicado no Loaded
        }

        var visibilidade = ViewModel.Filtros.Ciclo?.Id is null ? Visibility.Visible : Visibility.Collapsed;
        if (ColunaCiclo.Visibility == visibilidade && !forcar)
        {
            return;
        }

        ColunaCiclo.Visibility = visibilidade;
        RecalcularLarguras();
    }

    /// <summary>Reatribui as larguras das colunas para o DataGrid refazer o cálculo (evita colunas com largura zero).</summary>
    private void RecalcularLarguras() =>
        Dispatcher.BeginInvoke(DispatcherPriority.Loaded, () =>
        {
            foreach (var coluna in Grade.Columns)
            {
                var largura = coluna.Width;
                coluna.Width = new DataGridLength(0);
                coluna.Width = largura;
            }
        });

    public AtividadesViewModel ViewModel { get; }

    private void AoClicarDuasVezes(object sender, MouseButtonEventArgs e)
    {
        if (e.OriginalSource is DependencyObject origem
            && EncontrarAncestral<System.Windows.Controls.Primitives.TextBoxBase>(origem) is null // duplo clique nas anotações seleciona a palavra
            && EncontrarAncestral<DataGridRow>(origem) is { Item: AtividadeItemViewModel item })
        {
            ViewModel.EditarCommand.Execute(item);
        }
    }

    /// <summary>Anotações digitadas na linha expandida (tarefa 44): grava na hora.</summary>
    private void AoEditarAnotacoes(object sender, TextChangedEventArgs e)
    {
        if (sender is FrameworkElement { DataContext: AtividadeItemViewModel item })
        {
            ViewModel.SalvarAnotacoes(item);
        }
    }

    private async void AoPressionarTeclaNaGrade(object sender, KeyEventArgs e)
    {
        // Com Alt, a tecla real vem em SystemKey.
        var tecla = e.Key == Key.System ? e.SystemKey : e.Key;

        // Digitando nas anotações da linha expandida: as teclas são do texto, não atalhos da grade.
        if (e.OriginalSource is DependencyObject origemTecla
            && EncontrarAncestral<System.Windows.Controls.Primitives.TextBoxBase>(origemTecla) is not null)
        {
            // Ctrl+D/R/T são KeyBindings da grade e disparariam ao subir o evento.
            if (Keyboard.Modifiers == ModifierKeys.Control && tecla is Key.D or Key.R or Key.T)
            {
                e.Handled = true;
            }

            return;
        }

        if (tecla == Key.S && Keyboard.Modifiers == ModifierKeys.Alt)
        {
            // Alt+S: abre o seletor de status da linha selecionada (tarefa 39).
            e.Handled = true;
            AbrirSeletorStatusDaLinha();
        }
        else if (tecla is Key.Up or Key.Down && Keyboard.Modifiers == ModifierKeys.Alt)
        {
            e.Handled = true;
            if (await ViewModel.MoverAsync(tecla == Key.Up ? -1 : +1))
            {
                FocarLinhaSelecionada();
            }
        }
        else if (tecla == Key.Enter && Keyboard.Modifiers == ModifierKeys.Control)
        {
            e.Handled = true;
            if (ViewModel.ConcluirCommand.CanExecute(null))
            {
                await ViewModel.ConcluirCommand.ExecuteAsync(null);
                FocarLinhaSelecionada();
            }
        }
        else if (e.Key is Key.Enter or Key.F2 && Grade.SelectedItem is AtividadeItemViewModel item)
        {
            ViewModel.EditarCommand.Execute(item);
            e.Handled = true;
        }
        else if (e.Key == Key.Space && Keyboard.Modifiers == ModifierKeys.None)
        {
            ViewModel.AlternarExpansaoSelecionada(); // tarefa 44: passo a passo e observações
            e.Handled = true;
        }
        else if (e.Key == Key.Delete && ViewModel.ExcluirCommand.CanExecute(null))
        {
            ViewModel.ExcluirCommand.Execute(null);
            e.Handled = true;
        }
    }

    private void AbrirSeletorStatusDaLinha()
    {
        if (Grade.SelectedItem is not { } item)
        {
            return;
        }

        Grade.ScrollIntoView(item);
        Grade.UpdateLayout();
        if (Grade.ItemContainerGenerator.ContainerFromItem(item) is DataGridRow linha
            && EncontrarDescendente<Controles.SeletorStatus>(linha) is { } seletor)
        {
            seletor.Abrir();
        }
    }

    private static T? EncontrarDescendente<T>(DependencyObject elemento)
        where T : DependencyObject
    {
        for (var i = 0; i < VisualTreeHelper.GetChildrenCount(elemento); i++)
        {
            var filho = VisualTreeHelper.GetChild(elemento, i);
            if (filho is T encontrado)
            {
                return encontrado;
            }

            if (EncontrarDescendente<T>(filho) is { } neto)
            {
                return neto;
            }
        }

        return null;
    }

    /// <summary>Depois de recarregar a grade, devolve o foco do teclado à linha selecionada (para repetir Alt+↑/↓).</summary>
    private void FocarLinhaSelecionada() =>
        Dispatcher.BeginInvoke(DispatcherPriority.Loaded, () =>
        {
            if (Grade.SelectedItem is not { } item)
            {
                return;
            }

            Grade.ScrollIntoView(item);
            Grade.UpdateLayout();
            if (Grade.ItemContainerGenerator.ContainerFromItem(item) is DataGridRow linha)
            {
                linha.Focus();
            }
        });

    private void AoMudarSelecao(object sender, SelectionChangedEventArgs e)
    {
        // No quadro, a contagem vem da seleção dos cartões (a grade escondida só acompanha a "Selecionada").
        if (!ViewModel.ModoQuadro)
        {
            ViewModel.QuantidadeSelecionada = Grade.SelectedItems.Count;
        }
    }

    /// <summary>
    /// Ordena dentro de cada dia: o agrupamento por data (mais recente primeiro) é sempre mantido.
    /// A ordenação é só da visão; o terceiro clique volta à ordem manual.
    /// </summary>
    private void AoOrdenar(object sender, DataGridSortingEventArgs e)
    {
        e.Handled = true;
        if (ViewModel.ItensView is not ListCollectionView visao || string.IsNullOrEmpty(e.Column.SortMemberPath))
        {
            return;
        }

        // Ciclo do clique: crescente → decrescente → volta à ordem manual.
        if (e.Column.SortDirection == ListSortDirection.Descending)
        {
            visao.SortDescriptions.Clear();
            e.Column.SortDirection = null;
            return;
        }

        var direcao = e.Column.SortDirection == ListSortDirection.Ascending
            ? ListSortDirection.Descending
            : ListSortDirection.Ascending;

        using (visao.DeferRefresh())
        {
            visao.SortDescriptions.Clear();
            visao.SortDescriptions.Add(new SortDescription(nameof(AtividadeItemViewModel.DiaParaOrdenar), ListSortDirection.Descending));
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

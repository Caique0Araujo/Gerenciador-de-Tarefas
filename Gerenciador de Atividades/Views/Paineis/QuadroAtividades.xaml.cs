using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using Gerenciador_de_Atividades.Helpers;
using Gerenciador_de_Atividades.ViewModels.Pages;
using Gerenciador_de_Atividades.Views.Controles;
using Gerenciador_de_Atividades.Views.Pages;

namespace Gerenciador_de_Atividades.Views.Paineis;

/// <summary>
/// Quadro Kanban da tela de Atividades (tarefa 40): seleção de cartões, teclado e arrastar e soltar entre colunas.
/// As regras (mudar status/data, copiar, ordem) ficam no <see cref="AtividadesViewModel"/>.
/// </summary>
public partial class QuadroAtividades : UserControl
{
    private const string FormatoArraste = "GerenciadorAtividades.CartaoAtividade";

    private Point? _inicioArraste;
    private AtividadeItemViewModel? _itemArraste;

    public QuadroAtividades()
    {
        InitializeComponent();
    }

    private AtividadesViewModel? ViewModel => (DataContext as AtividadesPage)?.ViewModel;

    // ---------------- Seleção e clique ----------------

    private void AoPressionarCartao(object sender, MouseButtonEventArgs e)
    {
        if (sender is not FrameworkElement { DataContext: AtividadeItemViewModel item } cartao || ViewModel is not { } vm
            || DentroDeControleInterativo(e.OriginalSource as DependencyObject, cartao))
        {
            return;
        }

        Focus();

        if (e.ClickCount == 2)
        {
            vm.EditarCommand.Execute(item);
            e.Handled = true;
            return;
        }

        var alternar = (Keyboard.Modifiers & (ModifierKeys.Control | ModifierKeys.Shift)) != 0;
        vm.SelecionarNoQuadro(item, alternar);

        _inicioArraste = e.GetPosition(this);
        _itemArraste = item;
        e.Handled = true;
    }

    private void AoClicarDireitoNoCartao(object sender, MouseButtonEventArgs e)
    {
        if (sender is FrameworkElement { DataContext: AtividadeItemViewModel item } && ViewModel is { } vm)
        {
            Focus();

            // Clique direito num cartão fora da seleção seleciona só ele (o menu age sobre a seleção).
            if (!item.SelecionadoNoQuadro)
            {
                vm.SelecionarNoQuadro(item, alternar: false);
            }
        }
    }

    private void AoSoltarBotaoDoMouse(object sender, MouseButtonEventArgs e)
    {
        _inicioArraste = null;
        _itemArraste = null;
    }

    /// <summary>Cliques em botões e no seletor de status do cartão não selecionam nem iniciam arraste.</summary>
    private static bool DentroDeControleInterativo(DependencyObject? origem, DependencyObject cartao)
    {
        for (var elemento = origem; elemento is not null && elemento != cartao; elemento = Pai(elemento))
        {
            if (elemento is ButtonBase or SeletorStatus)
            {
                return true;
            }
        }

        return false;
    }

    // ---------------- Arrastar e soltar ----------------

    private void AoMoverNoCartao(object sender, MouseEventArgs e)
    {
        if (e.LeftButton != MouseButtonState.Pressed || _inicioArraste is not Point inicio || _itemArraste is not { } item)
        {
            return;
        }

        var posicao = e.GetPosition(this);
        if (Math.Abs(posicao.X - inicio.X) < SystemParameters.MinimumHorizontalDragDistance
            && Math.Abs(posicao.Y - inicio.Y) < SystemParameters.MinimumVerticalDragDistance)
        {
            return;
        }

        _inicioArraste = null;
        _itemArraste = null;

        try
        {
            DragDrop.DoDragDrop((DependencyObject)sender, new DataObject(FormatoArraste, item), DragDropEffects.Move | DragDropEffects.Copy);
        }
        finally
        {
            foreach (var coluna in ViewModel?.Colunas ?? [])
            {
                coluna.RealceArraste = false;
            }
        }
    }

    private void AoArrastarSobreColuna(object sender, DragEventArgs e)
    {
        var coluna = (sender as FrameworkElement)?.DataContext as ColunaQuadroViewModel;
        e.Effects = Efeito(e, coluna);
        if (coluna is not null)
        {
            coluna.RealceArraste = e.Effects != DragDropEffects.None;
        }

        e.Handled = true;
    }

    private void AoSairDaColuna(object sender, DragEventArgs e)
    {
        if ((sender as FrameworkElement)?.DataContext is ColunaQuadroViewModel coluna)
        {
            coluna.RealceArraste = false;
        }
    }

    private async void AoSoltarNaColuna(object sender, DragEventArgs e)
    {
        if (sender is not FrameworkElement { DataContext: ColunaQuadroViewModel coluna } elementoColuna || ViewModel is not { } vm)
        {
            return;
        }

        coluna.RealceArraste = false;
        var efeito = Efeito(e, coluna);
        if (efeito == DragDropEffects.None || e.Data.GetData(FormatoArraste) is not AtividadeItemViewModel item)
        {
            return;
        }

        e.Handled = true;
        var indice = IndiceDeSoltura(elementoColuna, e, item);
        await vm.SoltarNoQuadroAsync(item, coluna, indice, copiar: efeito == DragDropEffects.Copy);
        Focus();
    }

    /// <summary>Copiar (Ctrl, só no quadro por dia), mover, ou nada (coluna que não aceita / dado de outro tipo).</summary>
    private DragDropEffects Efeito(DragEventArgs e, ColunaQuadroViewModel? coluna)
    {
        if (coluna is not { AceitaSoltar: true } || !e.Data.GetDataPresent(FormatoArraste))
        {
            return DragDropEffects.None;
        }

        var ctrl = (e.KeyStates & DragDropKeyStates.ControlKey) != 0;
        return ctrl && ViewModel?.PorDia == true ? DragDropEffects.Copy : DragDropEffects.Move;
    }

    /// <summary>Posição de soltura entre os cartões visíveis da coluna (sem contar o cartão arrastado).</summary>
    private static int IndiceDeSoltura(FrameworkElement coluna, DragEventArgs e, AtividadeItemViewModel arrastado)
    {
        if (EncontrarDescendente<ItemsControl>(coluna, c => c.Name == "Cartoes") is not { } cartoes)
        {
            return int.MaxValue;
        }

        var indice = 0;
        for (var i = 0; i < cartoes.Items.Count; i++)
        {
            if (ReferenceEquals(cartoes.Items[i], arrastado))
            {
                continue;
            }

            if (cartoes.ItemContainerGenerator.ContainerFromIndex(i) is FrameworkElement conteiner
                && e.GetPosition(conteiner).Y < conteiner.ActualHeight / 2)
            {
                return indice;
            }

            indice++;
        }

        return indice;
    }

    // ---------------- Teclado ----------------

    private async void AoPressionarTecla(object sender, KeyEventArgs e)
    {
        if (ViewModel is not { } vm || e.OriginalSource is TextBoxBase)
        {
            return;
        }

        var tecla = e.Key == Key.System ? e.SystemKey : e.Key;
        var modificadores = Keyboard.Modifiers;

        switch (tecla)
        {
            case Key.S when modificadores == ModifierKeys.Alt:
                e.Handled = true;
                AbrirSeletorDoSelecionado();
                break;

            case Key.Left or Key.Right when modificadores == ModifierKeys.Alt:
                e.Handled = true;
                await vm.MoverDeColunaAsync(tecla == Key.Left ? -1 : +1);
                Focus();
                break;

            case Key.Up or Key.Down when modificadores == ModifierKeys.Alt:
                e.Handled = true;
                await vm.MoverAsync(tecla == Key.Up ? -1 : +1);
                Focus();
                break;

            case Key.Enter when modificadores == ModifierKeys.Control:
                e.Handled = true;
                if (vm.ConcluirCommand.CanExecute(null))
                {
                    await vm.ConcluirCommand.ExecuteAsync(null);
                }

                Focus();
                break;

            case Key.Enter or Key.F2 when modificadores == ModifierKeys.None && vm.Selecionada is { } selecionada:
                e.Handled = true;
                vm.EditarCommand.Execute(selecionada);
                break;

            case Key.Delete when modificadores == ModifierKeys.None:
                e.Handled = true;
                if (vm.ExcluirCommand.CanExecute(null))
                {
                    vm.ExcluirCommand.Execute(null);
                }

                break;

            case Key.Up or Key.Down or Key.Left or Key.Right when modificadores == ModifierKeys.None:
                e.Handled = true;
                var destino = tecla switch
                {
                    Key.Up => vm.Navegar(0, -1),
                    Key.Down => vm.Navegar(0, +1),
                    Key.Left => vm.Navegar(-1, 0),
                    _ => vm.Navegar(+1, 0),
                };
                if (destino is not null)
                {
                    EncontrarCartao(destino)?.BringIntoView();
                }

                break;
        }
    }

    private void AbrirSeletorDoSelecionado()
    {
        if (ViewModel?.Selecionada is { } item && EncontrarCartao(item) is { } cartao
            && EncontrarDescendente<SeletorStatus>(cartao) is { } seletor)
        {
            cartao.BringIntoView();
            seletor.Abrir();
        }
    }

    // ---------------- Árvore visual ----------------

    private FrameworkElement? EncontrarCartao(AtividadeItemViewModel item) =>
        EncontrarDescendente<Border>(this, b => b.Name == "Cartao" && ReferenceEquals(b.DataContext, item));

    private static T? EncontrarDescendente<T>(DependencyObject elemento, Func<T, bool>? condicao = null)
        where T : DependencyObject
    {
        for (var i = 0; i < VisualTreeHelper.GetChildrenCount(elemento); i++)
        {
            var filho = VisualTreeHelper.GetChild(elemento, i);
            if (filho is T encontrado && (condicao is null || condicao(encontrado)))
            {
                return encontrado;
            }

            if (EncontrarDescendente(filho, condicao) is { } neto)
            {
                return neto;
            }
        }

        return null;
    }

    private static DependencyObject? Pai(DependencyObject elemento) =>
        elemento is Visual or System.Windows.Media.Media3D.Visual3D
            ? VisualTreeHelper.GetParent(elemento)
            : LogicalTreeHelper.GetParent(elemento);
}

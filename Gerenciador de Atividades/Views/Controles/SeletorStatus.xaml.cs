using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Shapes;
using System.Windows.Threading;
using Gerenciador_de_Atividades.Models;
using Gerenciador_de_Atividades.ViewModels;

namespace Gerenciador_de_Atividades.Views.Controles;

/// <summary>
/// Etiqueta de status clicável (tarefa 39): mostra o status e, ao clicar (ou <see cref="Abrir"/>, usado pelo Alt+S),
/// abre a lista para escolher outro. Ao escolher, executa <see cref="Comando"/> com um <see cref="EscolhaStatus"/>.
/// Reutilizado na grade de atividades e nos cartões do quadro Kanban.
/// </summary>
/// <remarks>
/// A lista é um <see cref="ContextMenu"/> sem pai lógico (só com <c>PlacementTarget</c>): assim os cliques nas opções
/// não sobem para a célula do DataGrid, que capturaria o mouse para a seleção de linhas e "engoliria" o clique.
/// </remarks>
public partial class SeletorStatus : UserControl
{
    public static readonly DependencyProperty StatusProperty = DependencyProperty.Register(
        nameof(Status),
        typeof(StatusAtividade),
        typeof(SeletorStatus),
        new PropertyMetadata(StatusAtividade.AFazer, (d, _) => ((SeletorStatus)d).AtualizarNome()));

    public static readonly DependencyProperty NomeStatusProperty = DependencyProperty.Register(
        nameof(NomeStatus),
        typeof(string),
        typeof(SeletorStatus),
        new PropertyMetadata(StatusAtividade.AFazer.Nome()));

    public static readonly DependencyProperty ItemProperty = DependencyProperty.Register(
        nameof(Item),
        typeof(object),
        typeof(SeletorStatus));

    public static readonly DependencyProperty ComandoProperty = DependencyProperty.Register(
        nameof(Comando),
        typeof(ICommand),
        typeof(SeletorStatus));

    private ContextMenu? _menu;
    private long _fechadoEm;

    public SeletorStatus()
    {
        InitializeComponent();
    }

    /// <summary>Status exibido.</summary>
    public StatusAtividade Status
    {
        get => (StatusAtividade)GetValue(StatusProperty);
        set => SetValue(StatusProperty, value);
    }

    /// <summary>Nome do status exibido ("A fazer", "Executando", "Concluída"); calculado a partir de <see cref="Status"/>.</summary>
    public string NomeStatus
    {
        get => (string)GetValue(NomeStatusProperty);
        private set => SetValue(NomeStatusProperty, value);
    }

    /// <summary>Item (linha/cartão) repassado no <see cref="EscolhaStatus"/>.</summary>
    public object? Item
    {
        get => GetValue(ItemProperty);
        set => SetValue(ItemProperty, value);
    }

    /// <summary>Comando executado com um <see cref="EscolhaStatus"/> quando o usuário escolhe um status diferente do atual.</summary>
    public ICommand? Comando
    {
        get => (ICommand?)GetValue(ComandoProperty);
        set => SetValue(ComandoProperty, value);
    }

    /// <summary>Abre a lista (atalho Alt+S na grade).</summary>
    public void Abrir()
    {
        if (_menu is { IsOpen: true })
        {
            return;
        }

        var menu = new ContextMenu
        {
            PlacementTarget = Botao,
            Placement = PlacementMode.Bottom,
            VerticalOffset = 4,
        };

        MenuItem? atual = null;
        foreach (var opcao in StatusAtividadeExtensoes.Opcoes)
        {
            var bolinha = new Ellipse { Width = 8, Height = 8 };
            bolinha.SetResourceReference(Shape.FillProperty, opcao.Valor switch
            {
                StatusAtividade.Executando => "AccentFillColorDefaultBrush",
                StatusAtividade.Concluida => "SystemFillColorSuccessBrush",
                _ => "TextFillColorTertiaryBrush",
            });

            var item = new MenuItem
            {
                Header = opcao.Nome,
                Icon = bolinha,
                IsChecked = opcao.Valor == Status,
                FontWeight = opcao.Valor == Status ? FontWeights.SemiBold : FontWeights.Normal,
                Tag = opcao.Valor,
            };
            item.Click += AoEscolher;
            menu.Items.Add(item);

            if (opcao.Valor == Status)
            {
                atual = item;
            }
        }

        menu.Opened += (_, _) =>
        {
            Botao.IsChecked = true;

            // Foco no status atual, para escolher com as setas + Enter (Esc fecha).
            Dispatcher.BeginInvoke(DispatcherPriority.Input, () => atual?.Focus());
        };
        menu.Closed += (_, _) =>
        {
            Botao.IsChecked = false;
            _fechadoEm = Environment.TickCount64;
            _menu = null;
        };

        _menu = menu;
        menu.IsOpen = true;
    }

    private void AtualizarNome() => NomeStatus = Status.Nome();

    private void AoClicar(object sender, RoutedEventArgs e)
    {
        // O ToggleButton se marca sozinho no clique; quem controla a marcação é o menu (Opened/Closed).
        Botao.IsChecked = _menu is { IsOpen: true };

        // O clique que fecha o menu (fora dele, em cima da própria etiqueta) não deve reabri-lo.
        if (Environment.TickCount64 - _fechadoEm < 250)
        {
            return;
        }

        Abrir();
    }

    private void AoEscolher(object sender, RoutedEventArgs e)
    {
        if (sender is not MenuItem { Tag: StatusAtividade escolhido } || escolhido == Status)
        {
            return;
        }

        var escolha = new EscolhaStatus(Item, escolhido);
        if (Comando?.CanExecute(escolha) == true)
        {
            Comando.Execute(escolha);
        }
    }
}

using Gerenciador_de_Atividades.Models;
using Gerenciador_de_Atividades.ViewModels.Dialogos;
using Gerenciador_de_Atividades.Views.Dialogos;
using Wpf.Ui;
using Wpf.Ui.Controls;

namespace Gerenciador_de_Atividades.Services;

public interface IDialogoService
{
    Task<bool> ConfirmarAsync(string titulo, string mensagem, string textoConfirmar = "Confirmar", bool perigoso = false);

    Task AlertarAsync(string titulo, string mensagem);

    /// <summary>Pergunta com duas opções + Cancelar. Retorna Primary, Secondary ou None (cancelado).</summary>
    Task<ContentDialogResult> EscolherAsync(string titulo, string mensagem, string opcaoPrincipal, string opcaoSecundaria);

    /// <summary>Abre o formulário de tipo. Retorna o tipo preenchido, ou nulo se cancelado.</summary>
    Task<TipoAtividade?> EditarTipoAsync(TipoAtividade? tipo, IReadOnlyList<TipoAtividade> existentes, bool emUso);

    /// <summary>Abre o formulário de projeto. Retorna o projeto preenchido, ou nulo se cancelado.</summary>
    Task<Projeto?> EditarProjetoAsync(Projeto? projeto, IReadOnlyList<Projeto> existentes, bool emUso);

    /// <summary>Lista de atalhos de teclado (F1).</summary>
    Task MostrarAtalhosAsync();

    /// <summary>Mostra o resumo da daily. Retorna verdadeiro se o usuário clicou em "Copiar".</summary>
    Task<bool> MostrarResumoDailyAsync(ResumoDailyViewModel resumo);

    /// <summary>Pede o nome de um ciclo. Retorna o nome, ou nulo se cancelado.</summary>
    Task<string?> PedirNomeCicloAsync(
        string titulo,
        string descricao,
        string nomeInicial,
        string textoConfirmar,
        Func<string, string?> validar,
        bool permiteCancelar = true);
}

/// <summary>Diálogos modais no estilo Windows 11 (ContentDialog do WPF-UI), exibidos dentro da janela.</summary>
public class DialogoService(IContentDialogService dialogos) : IDialogoService
{
    public async Task<bool> ConfirmarAsync(string titulo, string mensagem, string textoConfirmar = "Confirmar", bool perigoso = false)
    {
        var dialogo = new ContentDialog
        {
            Title = titulo,
            Content = Texto(mensagem),
            PrimaryButtonText = textoConfirmar,
            CloseButtonText = "Cancelar",
            DefaultButton = perigoso ? ContentDialogButton.Close : ContentDialogButton.Primary,
            PrimaryButtonAppearance = perigoso ? ControlAppearance.Danger : ControlAppearance.Primary,
            DialogMaxWidth = 480,
        };

        return await dialogos.ShowAsync(dialogo, CancellationToken.None) == ContentDialogResult.Primary;
    }

    public async Task AlertarAsync(string titulo, string mensagem)
    {
        var dialogo = new ContentDialog
        {
            Title = titulo,
            Content = Texto(mensagem),
            CloseButtonText = "OK",
            DefaultButton = ContentDialogButton.Close,
            DialogMaxWidth = 480,
        };

        await dialogos.ShowAsync(dialogo, CancellationToken.None);
    }

    public Task<ContentDialogResult> EscolherAsync(string titulo, string mensagem, string opcaoPrincipal, string opcaoSecundaria)
    {
        var dialogo = new ContentDialog
        {
            Title = titulo,
            Content = Texto(mensagem),
            PrimaryButtonText = opcaoPrincipal,
            SecondaryButtonText = opcaoSecundaria,
            CloseButtonText = "Cancelar",
            DefaultButton = ContentDialogButton.Primary,
            DialogMaxWidth = 520,
        };

        return dialogos.ShowAsync(dialogo, CancellationToken.None);
    }

    public async Task<TipoAtividade?> EditarTipoAsync(TipoAtividade? tipo, IReadOnlyList<TipoAtividade> existentes, bool emUso)
    {
        var formulario = new TipoFormViewModel(tipo, existentes, emUso);
        var resultado = await dialogos.ShowAsync(new TipoDialog(formulario), CancellationToken.None);
        return resultado == ContentDialogResult.Primary ? formulario.CriarResultado() : null;
    }

    public async Task<Projeto?> EditarProjetoAsync(Projeto? projeto, IReadOnlyList<Projeto> existentes, bool emUso)
    {
        var formulario = new ProjetoFormViewModel(projeto, existentes, emUso);
        var resultado = await dialogos.ShowAsync(new ProjetoDialog(formulario), CancellationToken.None);
        return resultado == ContentDialogResult.Primary ? formulario.CriarResultado() : null;
    }

    /// <summary>Atalhos exibidos no diálogo F1 (mantenha em sincronia com o CLAUDE.md §4.9).</summary>
    public static readonly IReadOnlyList<(string Teclas, string Acao)> Atalhos =
    [
        ("Ctrl+N", "Nova atividade"),
        ("Ctrl+D", "Repetir hoje as atividades selecionadas"),
        ("Enter / F2", "Editar a atividade selecionada"),
        ("Ctrl+S", "Salvar o formulário"),
        ("Ctrl+Shift+S", "Salvar e criar outra"),
        ("Esc", "Fechar o painel / cancelar"),
        ("Del", "Excluir as selecionadas (com desfazer)"),
        ("Ctrl+Z", "Desfazer a última exclusão"),
        ("Ctrl+R", "Marcar/desmarcar como registradas"),
        ("Ctrl+T", "Iniciar/pausar o cronômetro da selecionada"),
        ("Ctrl+Enter", "Concluir a selecionada (pausa o cronômetro se estiver nela)"),
        ("Alt+↑ / Alt+↓", "Mover a atividade para cima/baixo no dia"),
        ("Alt+S", "Mudar o status da selecionada (ou clique na etiqueta de status)"),
        ("Espaço", "Expandir/recolher subtarefas e observações da selecionada"),
        ("Ctrl+L", "Alternar entre lista e quadro Kanban"),
        ("Setas (quadro)", "Andar entre os cartões"),
        ("Alt+← / Alt+→ (quadro)", "Levar o cartão para a coluna ao lado"),
        ("Ctrl+F", "Buscar na listagem"),
        ("Ctrl+Shift+F", "Abrir o painel de filtros"),
        ("Ctrl+Shift+D", "Resumo para a daily"),
        ("F1", "Mostrar esta lista"),
    ];

    public async Task MostrarAtalhosAsync()
    {
        var grade = new System.Windows.Controls.Grid { Width = 420 };
        grade.ColumnDefinitions.Add(new System.Windows.Controls.ColumnDefinition { Width = new GridLength(130) });
        grade.ColumnDefinitions.Add(new System.Windows.Controls.ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

        for (var i = 0; i < Atalhos.Count; i++)
        {
            grade.RowDefinitions.Add(new System.Windows.Controls.RowDefinition { Height = GridLength.Auto });

            var tecla = new System.Windows.Controls.Border
            {
                Margin = new Thickness(0, 3, 12, 3),
                Padding = new Thickness(8, 2, 8, 2),
                CornerRadius = new CornerRadius(4),
                BorderThickness = new Thickness(1),
                HorizontalAlignment = HorizontalAlignment.Left,
                Child = new System.Windows.Controls.TextBlock
                {
                    Text = Atalhos[i].Teclas,
                    FontFamily = new System.Windows.Media.FontFamily("Consolas"),
                    FontSize = 12,
                },
            };
            tecla.SetResourceReference(System.Windows.Controls.Border.BackgroundProperty, "SubtleFillColorSecondaryBrush");
            tecla.SetResourceReference(System.Windows.Controls.Border.BorderBrushProperty, "CardStrokeColorDefaultBrush");
            System.Windows.Controls.Grid.SetRow(tecla, i);

            var acao = new System.Windows.Controls.TextBlock
            {
                Text = Atalhos[i].Acao,
                VerticalAlignment = VerticalAlignment.Center,
                TextWrapping = TextWrapping.Wrap,
            };
            System.Windows.Controls.Grid.SetRow(acao, i);
            System.Windows.Controls.Grid.SetColumn(acao, 1);

            grade.Children.Add(tecla);
            grade.Children.Add(acao);
        }

        var dialogo = new ContentDialog
        {
            Title = "Atalhos de teclado",
            Content = grade,
            CloseButtonText = "Fechar",
            DefaultButton = ContentDialogButton.Close,
            DialogMaxWidth = 520,
        };

        await dialogos.ShowAsync(dialogo, CancellationToken.None);
    }

    public async Task<bool> MostrarResumoDailyAsync(ResumoDailyViewModel resumo) =>
        await dialogos.ShowAsync(new ResumoDailyDialog(resumo), CancellationToken.None) == ContentDialogResult.Primary;

    public async Task<string?> PedirNomeCicloAsync(
        string titulo,
        string descricao,
        string nomeInicial,
        string textoConfirmar,
        Func<string, string?> validar,
        bool permiteCancelar = true)
    {
        var formulario = new NomeCicloFormViewModel(titulo, descricao, nomeInicial, validar);
        var dialogo = new NomeCicloDialog(formulario, permiteCancelar)
        {
            PrimaryButtonText = textoConfirmar,
            CloseButtonText = "Cancelar",
        };

        var resultado = await dialogos.ShowAsync(dialogo, CancellationToken.None);
        return resultado == ContentDialogResult.Primary ? formulario.Nome.Trim() : null;
    }

    private static System.Windows.Controls.TextBlock Texto(string mensagem) => new()
    {
        Text = mensagem,
        TextWrapping = TextWrapping.Wrap,
    };
}

public static class DialogoServiceExtensoes
{
    /// <summary>
    /// Ao copiar atividades com subtarefas, pergunta se elas vão junto (tarefa 44).
    /// Verdadeiro = copiar; falso = sem subtarefas (ou nenhuma tem); nulo = o usuário cancelou a cópia.
    /// </summary>
    public static async Task<bool?> PerguntarCopiarSubtarefasAsync(this IDialogoService dialogos, IEnumerable<Atividade> origens)
    {
        if (!origens.Any(a => a.Subtarefas.Count > 0))
        {
            return false;
        }

        var escolha = await dialogos.EscolherAsync(
            "Copiar subtarefas?",
            "A atividade copiada tem subtarefas. Quer copiá-las também? Elas vêm todas desmarcadas.",
            "Copiar com subtarefas",
            "Só a atividade");

        return escolha switch
        {
            ContentDialogResult.Primary => true,
            ContentDialogResult.Secondary => false,
            _ => null,
        };
    }
}

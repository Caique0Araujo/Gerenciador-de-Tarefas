using Wpf.Ui;
using Wpf.Ui.Controls;

namespace Gerenciador_de_Atividades.Services;

public interface INotificacaoService
{
    void Sucesso(string mensagem, string titulo = "Pronto");

    void Info(string mensagem, string titulo = "Informação");

    void Aviso(string mensagem, string titulo = "Atenção");

    void Erro(string mensagem, string titulo = "Erro");

    /// <summary>Notificação com um botão de ação (ex.: "Desfazer"), exibida por alguns segundos.</summary>
    void ComAcao(string mensagem, string textoAcao, Action acao, string titulo = "Pronto");
}

/// <summary>
/// Notificações discretas (snackbar) no rodapé da janela, no lugar de MessageBox.
/// </summary>
public class NotificacaoService(ISnackbarService snackbar) : INotificacaoService
{
    private static readonly TimeSpan Duracao = TimeSpan.FromSeconds(4);

    public void Sucesso(string mensagem, string titulo = "Pronto") =>
        Mostrar(titulo, mensagem, ControlAppearance.Success, SymbolRegular.Checkmark24);

    public void Info(string mensagem, string titulo = "Informação") =>
        Mostrar(titulo, mensagem, ControlAppearance.Info, SymbolRegular.Info24);

    public void Aviso(string mensagem, string titulo = "Atenção") =>
        Mostrar(titulo, mensagem, ControlAppearance.Caution, SymbolRegular.Warning24);

    public void Erro(string mensagem, string titulo = "Erro") =>
        Mostrar(titulo, mensagem, ControlAppearance.Danger, SymbolRegular.ErrorCircle24);

    public void ComAcao(string mensagem, string textoAcao, Action acao, string titulo = "Pronto")
    {
        var apresentador = snackbar.GetSnackbarPresenter();
        if (apresentador is null)
        {
            return;
        }

        var botao = new Button
        {
            Content = textoAcao,
            Appearance = ControlAppearance.Secondary,
            Margin = new Thickness(16, 0, 0, 0),
            VerticalAlignment = VerticalAlignment.Center,
        };

        var conteudo = new System.Windows.Controls.DockPanel { LastChildFill = true };
        System.Windows.Controls.DockPanel.SetDock(botao, System.Windows.Controls.Dock.Right);
        conteudo.Children.Add(botao);
        conteudo.Children.Add(new System.Windows.Controls.TextBlock
        {
            Text = mensagem,
            TextWrapping = TextWrapping.Wrap,
            VerticalAlignment = VerticalAlignment.Center,
        });

        var aviso = new Snackbar(apresentador)
        {
            Title = titulo,
            Content = conteudo,
            Appearance = ControlAppearance.Secondary,
            Icon = new SymbolIcon { Symbol = SymbolRegular.Info24 },
            Timeout = DuracaoComAcao,
        };

        botao.Click += async (_, _) =>
        {
            botao.IsEnabled = false;
            acao();
            await apresentador.HideCurrent();
        };

        aviso.Show(true);
    }

    private static readonly TimeSpan DuracaoComAcao = TimeSpan.FromSeconds(7);

    private void Mostrar(string titulo, string mensagem, ControlAppearance aparencia, SymbolRegular icone) =>
        snackbar.Show(titulo, mensagem, aparencia, new SymbolIcon { Symbol = icone }, Duracao);
}

using System.ComponentModel;
using Gerenciador_de_Atividades.Helpers;
using Gerenciador_de_Atividades.Services;
using Gerenciador_de_Atividades.ViewModels;
using Gerenciador_de_Atividades.Views.Pages;
using Wpf.Ui;

namespace Gerenciador_de_Atividades.Views;

public partial class MainWindow
{
    private readonly IEstadoJanelaService _estadoJanela;
    private readonly INavigationService _navegacao;
    private readonly IConfiguracaoService _configuracoes;

    /// <summary>Verdadeiro quando o usuário pediu para encerrar (menu "Sair" ou fim da sessão do Windows).</summary>
    private bool _saindo;

    public MainWindow(
        MainWindowViewModel viewModel,
        INavigationService navegacao,
        ISnackbarService snackbar,
        IContentDialogService dialogos,
        ITemaService tema,
        IEstadoJanelaService estadoJanela,
        IConfiguracaoService configuracoes,
        IVigiaCronometroService vigiaCronometro)
    {
        ViewModel = viewModel;
        DataContext = this;
        _estadoJanela = estadoJanela;
        _navegacao = navegacao;
        _configuracoes = configuracoes;

        tema.Inicializar(this);

        InitializeComponent();

        snackbar.SetSnackbarPresenter(ApresentadorNotificacoes);
        dialogos.SetDialogHost(HostDialogos);
        navegacao.SetNavigationControl(NavegacaoRaiz);

        _estadoJanela.Restaurar(this);

        Loaded += AoCarregar;

        // Desligar/sair do Windows: encerra de verdade, mesmo com "fechar para a bandeja" ligado.
        Application.Current.SessionEnding += (_, _) => _saindo = true;

        // A pergunta da hora limite precisa da janela visível (o app pode estar na bandeja).
        vigiaCronometro.MostrarJanela = MostrarJanela;
    }

    public MainWindowViewModel ViewModel { get; }

    /// <summary>Mostra a janela (vinda da bandeja ou minimizada) e a traz para frente.</summary>
    public void MostrarJanela()
    {
        if (!IsVisible)
        {
            Show();
        }

        if (WindowState == WindowState.Minimized)
        {
            WindowState = WindowState.Normal;
        }

        Activate();
        Topmost = true;  // garante que fique na frente de outras janelas
        Topmost = false;
        Focus();
    }

    private async void AoCarregar(object sender, RoutedEventArgs e)
    {
        _navegacao.Navigate(typeof(AtividadesPage));

        try
        {
            await ViewModel.InicializarAsync();
        }
        catch (Exception ex)
        {
            Log.Erro("Falha ao inicializar a janela principal.", ex);
        }
    }

    private void AoClicarIniciarNovoCiclo(object sender, RoutedEventArgs e) =>
        ViewModel.IniciarNovoCicloCommand.Execute(null);

    private void AoClicarCronometro(object sender, RoutedEventArgs e) => ViewModel.IrParaAtividadeCronometrada();

    private void AoClicarPendencias(object sender, RoutedEventArgs e)
    {
        _navegacao.Navigate(typeof(AtividadesPage));
        ViewModel.MostrarPendencias();
    }

    private void AoClicarGerenciarCiclos(object sender, RoutedEventArgs e) =>
        _navegacao.Navigate(typeof(CiclosPage));

    // ---------------- Bandeja do sistema ----------------

    private void AoClicarIconeBandeja(Wpf.Ui.Tray.Controls.NotifyIcon sender, RoutedEventArgs e) => MostrarJanela();

    private void AoClicarAbrirPelaBandeja(object sender, RoutedEventArgs e) => MostrarJanela();

    private void AoClicarNovaAtividadePelaBandeja(object sender, RoutedEventArgs e)
    {
        MostrarJanela();
        ViewModel.NovaAtividadeCommand.Execute(null);
    }

    private void AoClicarDailyPelaBandeja(object sender, RoutedEventArgs e)
    {
        MostrarJanela();
        ViewModel.AbrirDailyCommand.Execute(null);
    }

    private void AoClicarCronometroPelaBandeja(object sender, RoutedEventArgs e)
    {
        // Retomar uma atividade de outro dia abre uma pergunta: a janela precisa estar visível.
        if (!ViewModel.CronometroVisivel)
        {
            MostrarJanela();
        }

        ViewModel.AlternarCronometroPelaBandejaCommand.Execute(null);
    }

    private void AoClicarSairPelaBandeja(object sender, RoutedEventArgs e)
    {
        _saindo = true;
        Close();
    }

    protected override void OnClosing(CancelEventArgs e)
    {
        _estadoJanela.Salvar(this);

        if (!_saindo && FecharParaBandeja())
        {
            // Fecha só a janela: o app continua na bandeja (inclusive o cronômetro).
            e.Cancel = true;
            Hide();
            return;
        }

        base.OnClosing(e);
    }

    protected override void OnClosed(EventArgs e)
    {
        // Remove o ícone da bandeja na hora (senão ele fica "fantasma" até passar o mouse).
        IconeBandeja.Dispose();
        base.OnClosed(e);
    }

    private bool FecharParaBandeja()
    {
        try
        {
            return _configuracoes.FecharParaBandeja;
        }
        catch (Exception ex)
        {
            Log.Aviso($"Não foi possível ler a opção de bandeja: {ex.Message}");
            return false;
        }
    }
}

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

    public MainWindow(
        MainWindowViewModel viewModel,
        INavigationService navegacao,
        ISnackbarService snackbar,
        IContentDialogService dialogos,
        ITemaService tema,
        IEstadoJanelaService estadoJanela)
    {
        ViewModel = viewModel;
        DataContext = this;
        _estadoJanela = estadoJanela;
        _navegacao = navegacao;

        tema.Inicializar(this);

        InitializeComponent();

        snackbar.SetSnackbarPresenter(ApresentadorNotificacoes);
        dialogos.SetDialogHost(HostDialogos);
        navegacao.SetNavigationControl(NavegacaoRaiz);

        _estadoJanela.Restaurar(this);

        Loaded += AoCarregar;
    }

    public MainWindowViewModel ViewModel { get; }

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

    protected override void OnClosing(CancelEventArgs e)
    {
        _estadoJanela.Salvar(this);
        base.OnClosing(e);
    }
}

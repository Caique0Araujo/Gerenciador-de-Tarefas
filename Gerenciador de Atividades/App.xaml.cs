using System.Windows.Markup;
using System.Windows.Threading;
using CommunityToolkit.Mvvm.Messaging;
using Gerenciador_de_Atividades.Data;
using Gerenciador_de_Atividades.Data.Repositorios;
using Gerenciador_de_Atividades.Helpers;
using Gerenciador_de_Atividades.Services;
using Gerenciador_de_Atividades.Services.Planilha;
using Gerenciador_de_Atividades.ViewModels;
using Gerenciador_de_Atividades.ViewModels.Pages;
using Gerenciador_de_Atividades.Views;
using Gerenciador_de_Atividades.Views.Pages;
using Wpf.Ui;
using Wpf.Ui.DependencyInjection;

namespace Gerenciador_de_Atividades;

/// <summary>
/// Ponto de entrada: configura cultura, tratamento de erros e o Generic Host (injeção de dependência).
/// </summary>
public partial class App : Application
{
    private IHost? _host;

    /// <summary>Provedor de serviços da aplicação (use com moderação; prefira injeção pelo construtor).</summary>
    public static IServiceProvider Servicos =>
        ((App)Current)._host?.Services ?? throw new InvalidOperationException("O host ainda não foi iniciado.");

    protected override async void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        CaminhosApp.CriarPastas();
        ConfigurarCultura();
        RegistrarTratamentoDeErros();
        Log.Info("Aplicação iniciada.");

        try
        {
            _host = Host.CreateDefaultBuilder(e.Args)
                .ConfigureServices(ConfigurarServicos)
                .Build();

            await _host.StartAsync();

            // Banco: cria/atualiza o esquema antes de abrir qualquer tela.
            DapperConfig.Registrar();
            _host.Services.GetRequiredService<Migrador>().Executar();

            var janela = _host.Services.GetRequiredService<MainWindow>();
            MainWindow = janela;
            janela.Show();
        }
        catch (Exception ex)
        {
            Log.Erro("Falha ao iniciar a aplicação.", ex);
            MessageBox.Show(
                $"Não foi possível iniciar o Gerenciador de Atividades.\n\n{ex.Message}\n\nDetalhes em: {CaminhosApp.PastaLogs}",
                "Erro ao iniciar",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
            Shutdown(-1);
        }
    }

    protected override void OnExit(ExitEventArgs e)
    {
        if (_host is not null)
        {
            _host.StopAsync(TimeSpan.FromSeconds(5)).GetAwaiter().GetResult();
            _host.Dispose();
        }

        Log.Info("Aplicação encerrada.");
        base.OnExit(e);
    }

    private static void ConfigurarServicos(HostBuilderContext contexto, IServiceCollection servicos)
    {
        // WPF-UI: navegação, notificações, diálogos e tema
        servicos.AddNavigationViewPageProvider();
        servicos.AddSingleton<INavigationService, NavigationService>();
        servicos.AddSingleton<ISnackbarService, SnackbarService>();
        servicos.AddSingleton<IContentDialogService, ContentDialogService>();

        // Relógio (permite testar regras que dependem da data)
        servicos.AddSingleton(TimeProvider.System);

        // Banco de dados e repositórios
        servicos.AddSingleton<IBanco>(_ => new Banco(CaminhosApp.ArquivoBanco));
        servicos.AddSingleton<Migrador>();
        servicos.AddSingleton<ITipoRepositorio, TipoRepositorio>();
        servicos.AddSingleton<IProjetoRepositorio, ProjetoRepositorio>();
        servicos.AddSingleton<ICicloRepositorio, CicloRepositorio>();
        servicos.AddSingleton<IAtividadeRepositorio, AtividadeRepositorio>();
        servicos.AddSingleton<IConfiguracaoRepositorio, ConfiguracaoRepositorio>();
        servicos.AddSingleton<ICronometroRepositorio, CronometroRepositorio>();
        servicos.AddSingleton<IDestinoPlanilhaRepositorio, DestinoPlanilhaRepositorio>();

        // Serviços da aplicação
        servicos.AddSingleton<IMessenger>(WeakReferenceMessenger.Default);
        servicos.AddSingleton<IConfiguracaoService, ConfiguracaoService>();
        servicos.AddSingleton<IDialogoService, DialogoService>();
        servicos.AddSingleton<ICicloService, CicloService>();
        servicos.AddSingleton<IFluxoCicloService, FluxoCicloService>();
        servicos.AddSingleton<IAtividadeService, AtividadeService>();
        servicos.AddSingleton<IAgrupamentoService>(sp => new AgrupamentoService(sp.GetRequiredService<IConfiguracaoRepositorio>()));
        servicos.AddSingleton<IResumoDailyService, ResumoDailyService>();
        servicos.AddSingleton<IRelatorioService, RelatorioService>();
        servicos.AddSingleton<ICronometroService, CronometroService>();
        servicos.AddSingleton<IFluxoCronometroService, FluxoCronometroService>();
        servicos.AddSingleton<ITemaService, TemaService>();
        servicos.AddSingleton<IEstadoJanelaService, EstadoJanelaService>();
        servicos.AddSingleton<INotificacaoService, NotificacaoService>();
        servicos.AddSingleton<IPlanilhaService, PlanilhaAppsScriptService>();
        servicos.AddSingleton<IRegistroPlanilhaService, RegistroPlanilhaService>();

        // Janela principal
        servicos.AddSingleton<MainWindow>();
        servicos.AddSingleton<MainWindowViewModel>();

        // ViewModels compartilhados (uma instância por página que usa)
        servicos.AddTransient<FiltrosViewModel>();

        // Páginas e ViewModels
        servicos.AddSingleton<AtividadesPage>();
        servicos.AddSingleton<AtividadesViewModel>();
        servicos.AddSingleton<RelatoriosPage>();
        servicos.AddSingleton<RelatoriosViewModel>();
        servicos.AddSingleton<ProjetosPage>();
        servicos.AddSingleton<ProjetosViewModel>();
        servicos.AddSingleton<TiposPage>();
        servicos.AddSingleton<TiposViewModel>();
        servicos.AddSingleton<CiclosPage>();
        servicos.AddSingleton<CiclosViewModel>();
        servicos.AddSingleton<ConfiguracoesPage>();
        servicos.AddSingleton<ConfiguracoesViewModel>();
        servicos.AddSingleton<RegistroPlanilhaConfigViewModel>();
    }

    private static void ConfigurarCultura()
    {
        var cultura = new CultureInfo("pt-BR");

        CultureInfo.DefaultThreadCurrentCulture = cultura;
        CultureInfo.DefaultThreadCurrentUICulture = cultura;
        Thread.CurrentThread.CurrentCulture = cultura;
        Thread.CurrentThread.CurrentUICulture = cultura;

        // Faz os bindings do WPF (datas, números) usarem pt-BR em vez de en-US.
        FrameworkElement.LanguageProperty.OverrideMetadata(
            typeof(FrameworkElement),
            new FrameworkPropertyMetadata(XmlLanguage.GetLanguage(cultura.IetfLanguageTag)));
    }

    private void RegistrarTratamentoDeErros()
    {
        DispatcherUnhandledException += AoOcorrerErroNaInterface;

        AppDomain.CurrentDomain.UnhandledException += (_, args) =>
            Log.Erro("Exceção não tratada (AppDomain).", args.ExceptionObject as Exception);

        TaskScheduler.UnobservedTaskException += (_, args) =>
        {
            Log.Erro("Exceção não observada em Task.", args.Exception);
            args.SetObserved();
        };
    }

    private void AoOcorrerErroNaInterface(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        Log.Erro("Exceção não tratada na interface.", e.Exception);

        MessageBox.Show(
            $"Ocorreu um erro inesperado:\n\n{e.Exception.Message}\n\nO aplicativo continuará aberto. Detalhes em: {CaminhosApp.PastaLogs}",
            "Erro inesperado",
            MessageBoxButton.OK,
            MessageBoxImage.Warning);

        e.Handled = true;
    }
}

using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.Messaging;
using Gerenciador_de_Atividades.Data.Repositorios;
using Gerenciador_de_Atividades.Helpers;
using Gerenciador_de_Atividades.Models;
using Gerenciador_de_Atividades.Services;
using Gerenciador_de_Atividades.ViewModels.Dialogos;
using Gerenciador_de_Atividades.ViewModels.Pages;
using Gerenciador_de_Atividades.Views.Pages;
using Wpf.Ui.Controls;

namespace Gerenciador_de_Atividades.ViewModels;

public partial class MainWindowViewModel : ObservableObject
{
    private readonly INotificacaoService _notificacao;
    private readonly ICicloService _ciclos;
    private readonly IFluxoCicloService _fluxoCiclo;
    private readonly IAtividadeRepositorio _atividades;
    private readonly AtividadesViewModel _paginaAtividades;
    private readonly IResumoDailyService _resumoDaily;
    private readonly IDialogoService _dialogos;
    private readonly TimeProvider _relogio;
    private readonly IConfiguracaoService _configuracoes;
    private readonly Wpf.Ui.INavigationService _navegacao;
    private readonly ICronometroService _cronometro;
    private readonly IFluxoCronometroService _fluxoCronometro;
    private readonly IVigiaCronometroService _vigiaCronometro;
    private bool _avisouTempoLongo;

    public MainWindowViewModel(
        INotificacaoService notificacao,
        ICicloService ciclos,
        IFluxoCicloService fluxoCiclo,
        IAtividadeRepositorio atividades,
        AtividadesViewModel paginaAtividades,
        IResumoDailyService resumoDaily,
        IDialogoService dialogos,
        TimeProvider relogio,
        IConfiguracaoService configuracoes,
        Wpf.Ui.INavigationService navegacao,
        ICronometroService cronometro,
        IFluxoCronometroService fluxoCronometro,
        IVigiaCronometroService vigiaCronometro,
        IMessenger mensageiro)
    {
        _vigiaCronometro = vigiaCronometro;
        _navegacao = navegacao;
        _cronometro = cronometro;
        _fluxoCronometro = fluxoCronometro;
        _cronometro.Tick += (_, _) => AtualizarCronometro();
        _cronometro.Alterado += (_, _) =>
        {
            _avisouTempoLongo = false;
            AtualizarCronometro();
        };
        _configuracoes = configuracoes;
        _resumoDaily = resumoDaily;
        _dialogos = dialogos;
        _relogio = relogio;
        _notificacao = notificacao;
        _ciclos = ciclos;
        _fluxoCiclo = fluxoCiclo;
        _atividades = atividades;
        _paginaAtividades = paginaAtividades;

        ItensMenu =
        [
            CriarItem("Atividades", SymbolRegular.TaskListLtr24, typeof(AtividadesPage)),
            CriarItem("Relatórios", SymbolRegular.ChartMultiple24, typeof(RelatoriosPage)),
            CriarItem("Projetos", SymbolRegular.Folder24, typeof(ProjetosPage)),
            CriarItem("Tipos", SymbolRegular.Tag24, typeof(TiposPage)),
            CriarItem("Ciclos", SymbolRegular.ArrowRepeatAll24, typeof(CiclosPage)),
        ];

        ItensRodape =
        [
            CriarItem("Configurações", SymbolRegular.Settings24, typeof(ConfiguracoesPage)),
        ];

        mensageiro.Register<MainWindowViewModel, CicloAtualAlteradoMensagem>(
            this,
            static (vm, mensagem) =>
            {
                vm.NomeCicloAtual = mensagem.Ciclo.Nome;
                vm.AtualizarPendencias();
            });

        mensageiro.Register<MainWindowViewModel, AtividadesAlteradasMensagem>(
            this,
            static (vm, _) => vm.AtualizarPendencias());
    }

    public string TituloAplicacao => "Gerenciador de Atividades";

    public ObservableCollection<object> ItensMenu { get; }

    public ObservableCollection<object> ItensRodape { get; }

    /// <summary>Nome do ciclo atual exibido na barra superior.</summary>
    [ObservableProperty]
    private string _nomeCicloAtual = "Sem ciclo";

    /// <summary>Tempo ainda não registrado no ciclo atual (ex.: "05:10 a registrar").</summary>
    [ObservableProperty]
    private string _textoPendencias = string.Empty;

    [ObservableProperty]
    private bool _temPendencias;

    /// <summary>Cronômetro ativo na barra superior.</summary>
    [ObservableProperty]
    private bool _cronometroVisivel;

    [ObservableProperty]
    private string _cronometroDescricao = string.Empty;

    [ObservableProperty]
    private string _cronometroTempo = "00:00:00";

    /// <summary>Dica do ícone da bandeja (mostra o cronômetro quando ligado).</summary>
    [ObservableProperty]
    private string _textoBandeja = "Gerenciador de Atividades";

    /// <summary>Item do menu da bandeja: "Pausar cronômetro" ou "Retomar cronômetro: ...".</summary>
    [ObservableProperty]
    private string _textoMenuCronometro = "Cronômetro: nenhuma atividade recente";

    [ObservableProperty]
    private bool _podeUsarCronometroPelaBandeja;

    /// <summary>Chamado quando a janela termina de carregar: garante que exista um ciclo atual.</summary>
    public async Task InicializarAsync()
    {
        await _fluxoCiclo.GarantirCicloAtualAsync();
        NomeCicloAtual = _ciclos.ObterAtual()?.Nome ?? "Sem ciclo";
        AtualizarPendencias();

        // Cronômetro que ficou ligado quando o app foi fechado.
        _cronometro.Restaurar();
        await _vigiaCronometro.VerificarHoraLimiteAsync(); // pode ter passado da hora limite com o app fechado
        if (_cronometro.DuracaoSuspeita(out var motivo))
        {
            _notificacao.Aviso($"{motivo} Ao pausar, você poderá somar ou descartar esse tempo.", "Cronômetro ligado");
        }
    }

    [RelayCommand]
    private Task PausarCronometro() => _fluxoCronometro.PausarAsync();

    private void AtualizarBandeja()
    {
        if (_cronometro.Ativo)
        {
            var descricao = _cronometro.Descricao ?? string.Empty;
            var texto = $"⏱ {Tempo.FormatarHHMMSS(_cronometro.SegundosDecorridos)} · {descricao}";
            TextoBandeja = texto.Length > 120 ? texto[..117] + "..." : texto; // limite do Windows: 128 caracteres
            TextoMenuCronometro = "Pausar cronômetro";
            PodeUsarCronometroPelaBandeja = true;
            return;
        }

        TextoBandeja = TituloAplicacao;
        if (_cronometro.UltimaAtividadeId is not null)
        {
            var ultima = _cronometro.UltimaDescricao ?? string.Empty;
            TextoMenuCronometro = $"Retomar cronômetro: {(ultima.Length > 40 ? ultima[..37] + "..." : ultima)}";
            PodeUsarCronometroPelaBandeja = true;
        }
        else
        {
            TextoMenuCronometro = "Cronômetro: nenhuma atividade recente";
            PodeUsarCronometroPelaBandeja = false;
        }
    }

    /// <summary>Clique na descrição do cronômetro: mostra a atividade na listagem.</summary>
    public void IrParaAtividadeCronometrada()
    {
        _navegacao.Navigate(typeof(AtividadesPage));
        if (_cronometro.AtividadeId is int id)
        {
            _paginaAtividades.SelecionarPorId(id);
        }
    }

    /// <summary>Menu da bandeja: pausa o cronômetro ligado ou retoma a última atividade cronometrada.</summary>
    [RelayCommand]
    private async Task AlternarCronometroPelaBandeja()
    {
        try
        {
            if (_cronometro.Ativo)
            {
                await _fluxoCronometro.PausarAsync();
                return;
            }

            if (_cronometro.UltimaAtividadeId is int id)
            {
                var atividade = _atividades.Obter(id);
                if (atividade is null)
                {
                    _notificacao.Aviso("A última atividade cronometrada não existe mais.");
                    return;
                }

                await _fluxoCronometro.AlternarAsync(atividade);
            }
        }
        catch (Exception ex)
        {
            Log.Erro("Falha no cronômetro pela bandeja.", ex);
            _notificacao.Erro(ex.Message);
        }
    }

    private void AtualizarCronometro()
    {
        CronometroVisivel = _cronometro.Ativo;
        AtualizarBandeja();
        if (!_cronometro.Ativo)
        {
            return;
        }

        CronometroDescricao = _cronometro.Descricao ?? string.Empty;
        CronometroTempo = Tempo.FormatarHHMMSS(_cronometro.SegundosDecorridos);

        if (!_avisouTempoLongo && _cronometro.DuracaoSuspeita(out var motivo))
        {
            _avisouTempoLongo = true;
            _notificacao.Aviso($"{motivo} Esqueceu ligado?", "Cronômetro");
        }
    }

    /// <summary>Recalcula o tempo pendente de registro no ciclo atual.</summary>
    public void AtualizarPendencias()
    {
        try
        {
            var ciclo = _ciclos.ObterAtual();
            var segundos = ciclo is null
                ? 0
                : _atividades.Listar(new FiltroAtividades { CicloId = ciclo.Id, Registrado = false }).Sum(a => a.DuracaoSegundos);

            TemPendencias = segundos > 0;
            TextoPendencias = $"{Tempo.FormatarHHMM(segundos)} a registrar";
        }
        catch (Exception ex)
        {
            Log.Aviso($"Falha ao calcular pendências: {ex.Message}");
        }
    }

    /// <summary>Clique no indicador: lista só as não registradas do ciclo atual.</summary>
    public void MostrarPendencias() => _paginaAtividades.Filtros.MostrarSomenteNaoRegistradas();

    [RelayCommand]
    private async Task IniciarNovoCiclo()
    {
        try
        {
            await _fluxoCiclo.IniciarNovoCicloAsync();
        }
        catch (Exception ex)
        {
            Log.Erro("Falha ao iniciar novo ciclo.", ex);
            _notificacao.Erro(ex.Message);
        }
    }

    /// <summary>Ctrl+N de qualquer tela: vai para Atividades e abre o painel de nova atividade.</summary>
    [RelayCommand]
    private async Task NovaAtividade()
    {
        _navegacao.Navigate(typeof(AtividadesPage));
        await _paginaAtividades.NovaAtividadeCommand.ExecuteAsync(null);
    }

    /// <summary>F1: lista de atalhos.</summary>
    [RelayCommand]
    private Task MostrarAtalhos() => _dialogos.MostrarAtalhosAsync();

    /// <summary>Resumo para a daily (botão "Daily" ou Ctrl+Shift+D).</summary>
    [RelayCommand]
    private async Task AbrirDaily()
    {
        try
        {
            var hoje = DateOnly.FromDateTime(_relogio.GetLocalNow().DateTime);
            var resumo = new ResumoDailyViewModel(_resumoDaily, hoje, _configuracoes.ResumoIncluirTempos, _configuracoes.ResumoIncluirHoje);

            if (await _dialogos.MostrarResumoDailyAsync(resumo))
            {
                Clipboard.SetText(resumo.Texto);
                _notificacao.Sucesso("Resumo copiado. É só colar no Teams/Slack.", "Copiado");
            }
        }
        catch (Exception ex)
        {
            Log.Erro("Falha no resumo da daily.", ex);
            _notificacao.Erro($"Não foi possível gerar o resumo: {ex.Message}");
        }
    }

    private static NavigationViewItem CriarItem(string titulo, SymbolRegular icone, Type pagina) =>
        new()
        {
            Content = titulo,
            Icon = new SymbolIcon { Symbol = icone },
            TargetPageType = pagina,
        };
}

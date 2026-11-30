using System.Diagnostics;
using CommunityToolkit.Mvvm.Messaging;
using Gerenciador_de_Atividades.Models;
using Gerenciador_de_Atividades.Data;
using Gerenciador_de_Atividades.Helpers;
using Gerenciador_de_Atividades.Services;

namespace Gerenciador_de_Atividades.ViewModels.Pages;

/// <summary>Dia da semana marcável na lista de dias úteis.</summary>
public partial class OpcaoDiaUtil(DayOfWeek dia, string nome) : ObservableObject
{
    public DayOfWeek Dia { get; } = dia;

    public string Nome { get; } = nome;

    [ObservableProperty]
    private bool _marcado;
}

/// <summary>Filtro marcável em "Mostrar na barra" (tarefa 41).</summary>
public partial class OpcaoFiltroBarra(FiltroBarra filtro, string nome) : ObservableObject
{
    public FiltroBarra Filtro { get; } = filtro;

    public string Nome { get; } = nome;

    [ObservableProperty]
    private bool _marcado;
}

/// <summary>Preferências: tema, dias úteis, padrão do código do card, opções da daily, registro em planilhas, dados e versão.</summary>
public partial class ConfiguracoesViewModel : ViewModelBase
{
    private readonly ITemaService _tema;
    private readonly IConfiguracaoService _configuracoes;
    private readonly IAgrupamentoService _agrupamento;
    private readonly INotificacaoService _notificacao;
    private readonly IMessenger _mensageiro;
    private bool _carregando;

    public ConfiguracoesViewModel(
        ITemaService tema,
        IConfiguracaoService configuracoes,
        IAgrupamentoService agrupamento,
        IBanco banco,
        INotificacaoService notificacao,
        RegistroPlanilhaConfigViewModel planilhas,
        IMessenger mensageiro)
    {
        Planilhas = planilhas;
        _mensageiro = mensageiro;

        FiltrosBarra =
        [
            new(FiltroBarra.Ciclo, "Ciclo"),
            new(FiltroBarra.Periodo, "Período"),
            new(FiltroBarra.Projeto, "Projeto"),
            new(FiltroBarra.Tipo, "Tipo"),
            new(FiltroBarra.Status, "Status"),
            new(FiltroBarra.Registrado, "Registro"),
        ];
        foreach (var opcao in FiltrosBarra)
        {
            opcao.PropertyChanged += (_, _) => SalvarFiltrosBarra();
        }
        _tema = tema;
        _configuracoes = configuracoes;
        _agrupamento = agrupamento;
        _notificacao = notificacao;
        CaminhoBanco = banco.CaminhoArquivo;

        var cultura = CultureInfo.GetCultureInfo("pt-BR");
        DiasSemana = new[]
        {
            DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday,
            DayOfWeek.Friday, DayOfWeek.Saturday, DayOfWeek.Sunday,
        }
        .Select(d => new OpcaoDiaUtil(d, FormatoData.Capitalizar(cultura.DateTimeFormat.GetAbbreviatedDayName(d).TrimEnd('.'))))
        .ToList();

        foreach (var dia in DiasSemana)
        {
            dia.PropertyChanged += (_, _) => SalvarDiasUteis();
        }
    }

    /// <summary>Filtros fixados na barra das telas de Atividades e Relatórios (os demais ficam no painel "Filtros").</summary>
    public IReadOnlyList<OpcaoFiltroBarra> FiltrosBarra { get; }

    /// <summary>Seção "Registro em planilhas" (tarefa 37).</summary>
    public RegistroPlanilhaConfigViewModel Planilhas { get; }

    public IReadOnlyList<string> OpcoesTema { get; } = ["Sistema (acompanha o Windows)", "Claro", "Escuro"];

    public IReadOnlyList<OpcaoDiaUtil> DiasSemana { get; }

    public string CaminhoBanco { get; }

    public string Versao { get; } =
        typeof(ConfiguracoesViewModel).Assembly.GetName().Version?.ToString(3) ?? "—";

    [ObservableProperty]
    private int _indiceTema;

    /// <summary>Fechar a janela mantém o app na bandeja.</summary>
    [ObservableProperty]
    private bool _fecharParaBandeja;

    /// <summary>Hora limite do cronômetro ligada (tarefa 42).</summary>
    [ObservableProperty]
    private bool _horaLimiteAtiva;

    /// <summary>Hora limite digitada ("18:00"); é salva assim que fica válida.</summary>
    [ObservableProperty]
    private string _horaLimiteTexto = string.Empty;

    [ObservableProperty]
    private string? _erroHoraLimite;

    /// <summary>Perguntar antes de pausar na hora limite (desligado: pausa sozinho).</summary>
    [ObservableProperty]
    private bool _horaLimitePerguntar;

    [ObservableProperty]
    private bool _resumoIncluirTempos;

    [ObservableProperty]
    private bool _resumoIncluirHoje;

    /// <summary>Expressão regular do código do card (editável; salva com o botão).</summary>
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(SalvarPadraoCommand))]
    private string _padraoCodigo = string.Empty;

    [ObservableProperty]
    private string _textoTestePadrao = "FSL-123 – Ajuste na tela de login";

    [ObservableProperty]
    private string _resultadoTestePadrao = string.Empty;

    [ObservableProperty]
    private string? _erroPadrao;

    protected override void AoEntrar()
    {
        _carregando = true;
        try
        {
            IndiceTema = (int)_tema.TemaAtual;
            FecharParaBandeja = _configuracoes.FecharParaBandeja;
            HoraLimiteAtiva = _configuracoes.HoraLimiteCronometroAtiva;
            HoraLimiteTexto = HoraLimite.Formatar(_configuracoes.HoraLimiteCronometro);
            ErroHoraLimite = null;
            HoraLimitePerguntar = _configuracoes.HoraLimiteCronometroPerguntar;
            ResumoIncluirTempos = _configuracoes.ResumoIncluirTempos;
            ResumoIncluirHoje = _configuracoes.ResumoIncluirHoje;
            PadraoCodigo = _configuracoes.PadraoCodigoCard;

            var naBarra = _configuracoes.FiltrosNaBarra;
            foreach (var opcao in FiltrosBarra)
            {
                opcao.Marcado = naBarra.Contains(opcao.Filtro);
            }

            var diasUteis = _configuracoes.DiasUteis;
            foreach (var dia in DiasSemana)
            {
                dia.Marcado = diasUteis.Contains(dia.Dia);
            }
        }
        finally
        {
            _carregando = false;
        }

        TestarPadrao();
        Planilhas.Carregar();
    }

    partial void OnIndiceTemaChanged(int value)
    {
        var tema = (TemaApp)value;
        if (!_carregando && tema != _tema.TemaAtual)
        {
            _tema.Aplicar(tema);
        }
    }

    partial void OnFecharParaBandejaChanged(bool value)
    {
        if (!_carregando)
        {
            _configuracoes.FecharParaBandeja = value;
        }
    }

    partial void OnHoraLimiteAtivaChanged(bool value)
    {
        if (!_carregando)
        {
            _configuracoes.HoraLimiteCronometroAtiva = value;
        }
    }

    partial void OnHoraLimiteTextoChanged(string value)
    {
        if (_carregando)
        {
            return;
        }

        if (!HoraLimite.TentarLer(value, out var hora))
        {
            ErroHoraLimite = "Use o formato HH:mm (ex.: 18:00).";
            return;
        }

        ErroHoraLimite = null;
        _configuracoes.HoraLimiteCronometro = hora;
    }

    partial void OnHoraLimitePerguntarChanged(bool value)
    {
        if (!_carregando)
        {
            _configuracoes.HoraLimiteCronometroPerguntar = value;
        }
    }

    partial void OnResumoIncluirTemposChanged(bool value)
    {
        if (!_carregando)
        {
            _configuracoes.ResumoIncluirTempos = value;
        }
    }

    partial void OnResumoIncluirHojeChanged(bool value)
    {
        if (!_carregando)
        {
            _configuracoes.ResumoIncluirHoje = value;
        }
    }

    partial void OnPadraoCodigoChanged(string value) => TestarPadrao();

    partial void OnTextoTestePadraoChanged(string value) => TestarPadrao();

    private bool PodeSalvarPadrao() => ErroPadrao is null && PadraoCodigo.Trim() != _configuracoes.PadraoCodigoCard;

    [RelayCommand(CanExecute = nameof(PodeSalvarPadrao))]
    private void SalvarPadrao()
    {
        try
        {
            _configuracoes.PadraoCodigoCard = PadraoCodigo;
            _agrupamento.RecarregarPadrao();
            _notificacao.Sucesso("Padrão do código do card salvo. Relatórios e daily já usam o novo padrão.");
        }
        catch (Exception ex)
        {
            ErroPadrao = ex.Message;
        }

        SalvarPadraoCommand.NotifyCanExecuteChanged();
    }

    [RelayCommand]
    private void RestaurarPadrao() => PadraoCodigo = AgrupamentoService.PadraoCodigoPadrao;

    [RelayCommand]
    private void AbrirPastaDados()
    {
        try
        {
            Process.Start(new ProcessStartInfo("explorer.exe", $"\"{Path.GetDirectoryName(CaminhoBanco)}\"") { UseShellExecute = true });
        }
        catch (Exception ex)
        {
            Log.Aviso($"Falha ao abrir a pasta de dados: {ex.Message}");
            _notificacao.Erro("Não foi possível abrir a pasta.");
        }
    }

    private void TestarPadrao()
    {
        ErroPadrao = AgrupamentoService.ValidarPadrao(PadraoCodigo);
        if (ErroPadrao is not null)
        {
            ResultadoTestePadrao = string.Empty;
        }
        else
        {
            var codigo = new AgrupamentoService(PadraoCodigo).ExtrairCodigo(TextoTestePadrao);
            ResultadoTestePadrao = codigo is null
                ? "Nenhum código reconhecido: esta descrição será agrupada pelo texto."
                : $"Código reconhecido: {codigo}";
        }

        SalvarPadraoCommand.NotifyCanExecuteChanged();
    }

    private void SalvarFiltrosBarra()
    {
        if (_carregando)
        {
            return;
        }

        _configuracoes.FiltrosNaBarra = FiltrosBarra.Where(o => o.Marcado).Select(o => o.Filtro).ToHashSet();
        _mensageiro.Send(new FiltrosNaBarraAlteradosMensagem());
    }

    private void SalvarDiasUteis()
    {
        if (_carregando)
        {
            return;
        }

        var marcados = DiasSemana.Where(d => d.Marcado).Select(d => d.Dia).ToHashSet();
        if (marcados.Count == 0)
        {
            _notificacao.Aviso("Mantenha pelo menos um dia útil.");
            _carregando = true;
            DiasSemana[0].Marcado = true;
            _carregando = false;
            marcados.Add(DiasSemana[0].Dia);
        }

        _configuracoes.DiasUteis = marcados;
    }
}

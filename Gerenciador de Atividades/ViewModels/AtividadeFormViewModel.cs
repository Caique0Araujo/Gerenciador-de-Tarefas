using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using Gerenciador_de_Atividades.Helpers;
using Gerenciador_de_Atividades.Models;
using Gerenciador_de_Atividades.Services;

namespace Gerenciador_de_Atividades.ViewModels;

/// <summary>
/// Formulário do painel lateral de atividade (criar/editar).
/// Tempo (HH:MM:SS) e Minutos ficam sincronizados; tipos que não exigem projeto ficam como "Geral".
/// </summary>
public partial class AtividadeFormViewModel : ObservableObject
{
    private static readonly HashSet<string> CamposDoFormulario =
    [
        nameof(Data), nameof(Tipo), nameof(Projeto), nameof(Descricao), nameof(TempoTexto),
        nameof(MinutosTexto), nameof(Ciclo), nameof(Registrado), nameof(Observacoes),
        nameof(TempoPrevistoTexto), nameof(Status),
    ];

    private readonly Atividade _original;
    private bool _carregando = true;
    private bool _sincronizandoTempo;
    private bool _ajusteAutomatico;
    private bool _projetoEscolhidoManualmente;
    private bool _statusEscolhidoManualmente;
    private bool _ajusteStatus;
    private bool _formatandoPrevisto;

    public AtividadeFormViewModel(
        Atividade atividade,
        IReadOnlyList<TipoAtividade> tipos,
        IReadOnlyList<Projeto> projetos,
        IReadOnlyList<Ciclo> ciclos,
        IReadOnlyList<Atividade> sugestoes)
    {
        _original = atividade;

        // Inativos só aparecem se já estiverem na atividade sendo editada.
        Tipos = tipos.Where(t => t.Ativo || t.Id == atividade.TipoId).ToList();
        Projetos = projetos.Where(p => p.Ativo || p.Id == atividade.ProjetoId).ToList();
        Ciclos = ciclos;
        Sugestoes = sugestoes.ToList();

        Data = atividade.Data?.ToDateTime(TimeOnly.MinValue);
        Tipo = Tipos.FirstOrDefault(t => t.Id == atividade.TipoId);
        Projeto = Projetos.FirstOrDefault(p => p.Id == atividade.ProjetoId);
        Descricao = atividade.Descricao;
        DefinirDuracao(atividade.DuracaoSegundos);
        Ciclo = Ciclos.FirstOrDefault(c => c.Id == atividade.CicloId);
        Registrado = atividade.Registrado;
        Observacoes = atividade.Observacoes;
        Status = atividade.Status;
        DefinirPrevisto(atividade.TempoPrevistoSegundos);

        // Cópias: cancelar o painel não pode mexer nas subtarefas da atividade original.
        Subtarefas = new(atividade.Subtarefas.Select(s => new Subtarefa { Texto = s.Texto, Concluida = s.Concluida }));
        foreach (var subtarefa in Subtarefas)
        {
            subtarefa.PropertyChanged += AoAlterarSubtarefa;
        }

        Subtarefas.CollectionChanged += AoAlterarListaDeSubtarefas;

        _carregando = false;
    }

    public bool EhNova => _original.Id == 0;

    /// <summary>Quando verdadeiro, o painel abre com o cursor no tempo (ex.: "Repetir hoje").</summary>
    public bool FocarTempoAoAbrir { get; init; }

    public string Titulo => EhNova ? "Nova atividade" : "Editar atividade";

    public IReadOnlyList<TipoAtividade> Tipos { get; }

    public IReadOnlyList<Projeto> Projetos { get; }

    public IReadOnlyList<Ciclo> Ciclos { get; }

    /// <summary>Atividades anteriores para o autocompletar da descrição (lista mutável exigida pelo AutoSuggestBox).</summary>
    public List<Atividade> Sugestoes { get; }

    /// <summary>Indica se o usuário alterou algo desde que o painel foi aberto.</summary>
    public bool Alterado { get; private set; }

    public int DuracaoSegundos { get; private set; }

    /// <summary>Tempo previsto interpretado (nulo = sem previsão).</summary>
    public int? TempoPrevistoSegundos { get; private set; }

    public IReadOnlyList<OpcaoStatus> OpcoesStatus => StatusAtividadeExtensoes.Opcoes;

    /// <summary>Passo a passo opcional (tarefa 44).</summary>
    public ObservableCollection<Subtarefa> Subtarefas { get; }

    /// <summary>Texto da subtarefa que está sendo digitada (Enter adiciona).</summary>
    [ObservableProperty]
    private string _novaSubtarefaTexto = string.Empty;

    [RelayCommand]
    private void AdicionarSubtarefa()
    {
        if (string.IsNullOrWhiteSpace(NovaSubtarefaTexto))
        {
            return;
        }

        var subtarefa = new Subtarefa { Texto = NovaSubtarefaTexto.Trim() };
        subtarefa.PropertyChanged += AoAlterarSubtarefa;
        Subtarefas.Add(subtarefa);
        NovaSubtarefaTexto = string.Empty;
    }

    [RelayCommand]
    private void RemoverSubtarefa(Subtarefa subtarefa)
    {
        subtarefa.PropertyChanged -= AoAlterarSubtarefa;
        Subtarefas.Remove(subtarefa);
    }

    private void AoAlterarSubtarefa(object? sender, PropertyChangedEventArgs e) => Alterado = true;

    private void AoAlterarListaDeSubtarefas(object? sender, NotifyCollectionChangedEventArgs e) => Alterado = true;

    /// <summary>Dia da atividade; vazio = "Sem data" (issue #10).</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(TemData))]
    private DateTime? _data;

    public bool TemData => Data is not null;

    /// <summary>Botão "Sem data" do painel: tira a data (o dia é escolhido depois).</summary>
    [RelayCommand]
    private void TirarData() => Data = null;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ProjetoHabilitado))]
    private TipoAtividade? _tipo;

    [ObservableProperty]
    private Projeto? _projeto;

    [ObservableProperty]
    private string _descricao = string.Empty;

    [ObservableProperty]
    private string _tempoTexto = string.Empty;

    [ObservableProperty]
    private string _minutosTexto = string.Empty;

    [ObservableProperty]
    private Ciclo? _ciclo;

    [ObservableProperty]
    private bool _registrado;

    [ObservableProperty]
    private string? _observacoes;

    [ObservableProperty]
    private string? _erroTempo;

    /// <summary>Estimativa opcional (só referência). Vazio = sem previsão.</summary>
    [ObservableProperty]
    private string _tempoPrevistoTexto = string.Empty;

    [ObservableProperty]
    private string? _erroPrevisto;

    /// <summary>Em atividade nova, acompanha o tempo (com tempo = Concluída; sem = A fazer) até o usuário escolher.</summary>
    [ObservableProperty]
    private StatusAtividade _status;

    [ObservableProperty]
    private string? _erro;

    /// <summary>O campo Projeto só vale para tipos que exigem projeto (ex.: Implementação).</summary>
    public bool ProjetoHabilitado => Tipo?.ExigeProjeto == true;

    partial void OnTipoChanged(TipoAtividade? value)
    {
        if (value?.ExigeProjeto != true)
        {
            Projeto = null;
        }
    }

    partial void OnProjetoChanged(Projeto? value)
    {
        if (!_carregando && !_ajusteAutomatico)
        {
            _projetoEscolhidoManualmente = value is not null;
        }
    }

    /// <summary>Ao digitar "FSL-123 ..." seleciona o projeto FalconSL (e o tipo Implementação, se preciso).</summary>
    partial void OnDescricaoChanged(string value)
    {
        if (_carregando || _projetoEscolhidoManualmente)
        {
            return;
        }

        var detectado = SiglaService.DetectarProjeto(value, Projetos);
        if (detectado is null || detectado == Projeto)
        {
            return;
        }

        _ajusteAutomatico = true;
        try
        {
            if (!ProjetoHabilitado && Tipos.FirstOrDefault(t => t.ExigeProjeto && t.Ativo) is { } tipoComProjeto)
            {
                Tipo = tipoComProjeto;
            }

            if (ProjetoHabilitado)
            {
                Projeto = detectado;
            }
        }
        finally
        {
            _ajusteAutomatico = false;
        }
    }

    /// <summary>
    /// Completa o código do card ao sair da descrição: "123 Ajuste" vira "FSL-123 – Ajuste" (com FSL selecionado),
    /// e "fsl-123 - Ajuste" vira "FSL-123 – Ajuste".
    /// </summary>
    public void CompletarCodigoDaDescricao()
    {
        var completa = SiglaService.CompletarCodigo(Descricao, ProjetoHabilitado ? Projeto : null, Projetos);
        if (completa != Descricao)
        {
            Descricao = completa;
        }
    }

    /// <summary>Marcar "Já registrada" troca o status para Concluída na hora (tarefa 39); desmarcar não volta.</summary>
    partial void OnRegistradoChanged(bool value)
    {
        if (_carregando || !value || _original.Registrado || Status == StatusAtividade.Concluida)
        {
            return;
        }

        _ajusteStatus = true;
        try
        {
            Status = StatusAtividade.Concluida;
        }
        finally
        {
            _ajusteStatus = false;
        }
    }

    partial void OnStatusChanged(StatusAtividade value)
    {
        if (!_carregando && !_ajusteStatus)
        {
            _statusEscolhidoManualmente = true;
        }
    }

    partial void OnTempoPrevistoTextoChanged(string value)
    {
        if (_formatandoPrevisto)
        {
            return;
        }

        if (string.IsNullOrWhiteSpace(value))
        {
            ErroPrevisto = null;
            TempoPrevistoSegundos = null;
        }
        else if (Tempo.TryParse(value, out var segundos))
        {
            ErroPrevisto = null;
            DefinirPrevisto(segundos);
        }
        else
        {
            ErroPrevisto = "Tempo previsto inválido. Exemplos: 2h, 1:30 ou 90 (minutos). Deixe vazio se não houver.";
        }
    }

    partial void OnTempoTextoChanged(string value) => AoDigitarTempo(value, ehMinutos: false);

    partial void OnMinutosTextoChanged(string value) => AoDigitarTempo(value, ehMinutos: true);

    /// <summary>Usuário escolheu uma descrição anterior no autocompletar: sugere o mesmo tipo e projeto.</summary>
    public void AplicarSugestao(Atividade anterior)
    {
        var tipo = Tipos.FirstOrDefault(t => t.Id == anterior.TipoId);
        if (tipo is not null)
        {
            Tipo = tipo;
        }

        if (ProjetoHabilitado && anterior.ProjetoId is not null)
        {
            Projeto = Projetos.FirstOrDefault(p => p.Id == anterior.ProjetoId) ?? Projeto;
        }
    }

    /// <summary>Validação dos campos do formulário (as regras de negócio completas ficam no AtividadeService).</summary>
    public bool Validar()
    {
        CompletarCodigoDaDescricao();
        AdicionarSubtarefa(); // texto digitado sem Enter não se perde ao salvar

        Erro = string.IsNullOrWhiteSpace(Descricao) ? "Informe a descrição da atividade."
            : ErroTempo is not null ? ErroTempo
            : ErroPrevisto is not null ? ErroPrevisto
            : Tipo is null ? "Escolha o tipo da atividade."
            : ProjetoHabilitado && Projeto is null ? $"O tipo \"{Tipo.Nome}\" exige um projeto."
            : Ciclo is null ? "Escolha o ciclo."
            : null;

        return Erro is null;
    }

    public Atividade CriarAtividade() => new()
    {
        Id = _original.Id,
        Data = Data is DateTime dia ? DateOnly.FromDateTime(dia) : null,
        TipoId = Tipo?.Id ?? 0,
        ProjetoId = ProjetoHabilitado ? Projeto?.Id : null,
        Descricao = Descricao.Trim(),
        DuracaoSegundos = DuracaoSegundos,
        CicloId = Ciclo?.Id ?? 0,
        Registrado = Registrado,
        DataRegistro = Registrado ? _original.DataRegistro : null,
        Observacoes = string.IsNullOrWhiteSpace(Observacoes) ? null : Observacoes.Trim(),
        Subtarefas = Subtarefas.Where(s => !string.IsNullOrWhiteSpace(s.Texto))
            .Select(s => new Subtarefa { Texto = s.Texto.Trim(), Concluida = s.Concluida }).ToList(),
        TempoPrevistoSegundos = TempoPrevistoSegundos,
        Status = Status,
        Ordem = _original.Ordem,
        CriadoEm = _original.CriadoEm,
    };

    protected override void OnPropertyChanged(PropertyChangedEventArgs e)
    {
        base.OnPropertyChanged(e);

        if (!_carregando && e.PropertyName is not null && CamposDoFormulario.Contains(e.PropertyName))
        {
            Alterado = true;
            if (e.PropertyName != nameof(TempoTexto) && e.PropertyName != nameof(MinutosTexto))
            {
                Erro = null;
            }
        }
    }

    private void AoDigitarTempo(string texto, bool ehMinutos)
    {
        if (_sincronizandoTempo)
        {
            return;
        }

        if (Tempo.TryParse(texto, out var segundos))
        {
            ErroTempo = null;
            Erro = null;
            DefinirDuracao(segundos);
            AjustarStatusPeloTempo();
        }
        else
        {
            ErroTempo = ehMinutos
                ? "Minutos inválidos. Use um número (ex.: 272) ou um tempo como 4h 32m."
                : "Tempo inválido. Exemplos: 4h 32m, 4:32, 1,5h ou 272 (minutos).";
        }
    }

    /// <summary>Atividade nova: criada com tempo nasce Concluída; sem tempo, A fazer (até o usuário escolher o status).</summary>
    private void AjustarStatusPeloTempo()
    {
        if (!EhNova || _statusEscolhidoManualmente || Registrado || Status == StatusAtividade.Executando)
        {
            return;
        }

        _ajusteStatus = true;
        try
        {
            Status = DuracaoSegundos > 0 ? StatusAtividade.Concluida : StatusAtividade.AFazer;
        }
        finally
        {
            _ajusteStatus = false;
        }
    }

    private void DefinirPrevisto(int? segundos)
    {
        TempoPrevistoSegundos = segundos;
        _formatandoPrevisto = true;
        try
        {
            TempoPrevistoTexto = segundos is int s ? Tempo.FormatarHHMMSS(s) : string.Empty;
        }
        finally
        {
            _formatandoPrevisto = false;
        }
    }

    /// <summary>Atualiza os dois campos a partir dos segundos, sem disparar nova interpretação.</summary>
    private void DefinirDuracao(int segundos)
    {
        DuracaoSegundos = segundos;
        _sincronizandoTempo = true;
        try
        {
            TempoTexto = Tempo.FormatarHHMMSS(segundos);
            MinutosTexto = Tempo.MinutosArredondados(segundos).ToString(CultureInfo.InvariantCulture);
        }
        finally
        {
            _sincronizandoTempo = false;
        }
    }
}

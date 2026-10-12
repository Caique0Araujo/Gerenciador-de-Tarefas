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
    ];

    private readonly Atividade _original;
    private bool _carregando = true;
    private bool _sincronizandoTempo;
    private bool _ajusteAutomatico;
    private bool _projetoEscolhidoManualmente;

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

        Data = atividade.Data.ToDateTime(TimeOnly.MinValue);
        Tipo = Tipos.FirstOrDefault(t => t.Id == atividade.TipoId);
        Projeto = Projetos.FirstOrDefault(p => p.Id == atividade.ProjetoId);
        Descricao = atividade.Descricao;
        DefinirDuracao(atividade.DuracaoSegundos);
        Ciclo = Ciclos.FirstOrDefault(c => c.Id == atividade.CicloId);
        Registrado = atividade.Registrado;
        Observacoes = atividade.Observacoes;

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

    [ObservableProperty]
    private DateTime? _data;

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

        Erro = Data is null ? "Informe a data."
            : string.IsNullOrWhiteSpace(Descricao) ? "Informe a descrição da atividade."
            : ErroTempo is not null ? ErroTempo
            : Tipo is null ? "Escolha o tipo da atividade."
            : ProjetoHabilitado && Projeto is null ? $"O tipo \"{Tipo.Nome}\" exige um projeto."
            : Ciclo is null ? "Escolha o ciclo."
            : null;

        return Erro is null;
    }

    public Atividade CriarAtividade() => new()
    {
        Id = _original.Id,
        Data = DateOnly.FromDateTime(Data ?? DateTime.Today),
        TipoId = Tipo?.Id ?? 0,
        ProjetoId = ProjetoHabilitado ? Projeto?.Id : null,
        Descricao = Descricao.Trim(),
        DuracaoSegundos = DuracaoSegundos,
        CicloId = Ciclo?.Id ?? 0,
        Registrado = Registrado,
        DataRegistro = Registrado ? _original.DataRegistro : null,
        Observacoes = string.IsNullOrWhiteSpace(Observacoes) ? null : Observacoes.Trim(),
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
        }
        else
        {
            ErroTempo = ehMinutos
                ? "Minutos inválidos. Use um número (ex.: 272) ou um tempo como 4h 32m."
                : "Tempo inválido. Exemplos: 4h 32m, 4:32, 1,5h ou 272 (minutos).";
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

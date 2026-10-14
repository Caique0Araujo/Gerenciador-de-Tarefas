using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Windows.Input;
using System.Windows.Threading;
using CommunityToolkit.Mvvm.Messaging;
using Gerenciador_de_Atividades.Data.Repositorios;
using Gerenciador_de_Atividades.Models;
using Gerenciador_de_Atividades.Services;
using TipoPeriodo = Gerenciador_de_Atividades.Services.Periodo;

namespace Gerenciador_de_Atividades.ViewModels;

public sealed record OpcaoPeriodo(TipoPeriodo Valor, string Nome);

public sealed record OpcaoCiclo(int? Id, string Nome);

public enum FiltroRegistrado
{
    Todos,
    Registradas,
    NaoRegistradas,
}

public sealed record OpcaoRegistrado(FiltroRegistrado Valor, string Nome);

/// <summary>Chip removível que representa um filtro ativo.</summary>
public sealed record ChipFiltro(string Texto, ICommand Remover);

/// <summary>Opção marcável (projeto, tipo, status) nos filtros de múltipla escolha.</summary>
public partial class OpcaoSelecionavel(int? id, string nome) : ObservableObject
{
    public int? Id { get; } = id;

    public string Nome { get; } = nome;

    [ObservableProperty]
    private bool _selecionado;
}

/// <summary>
/// Estado da barra de filtros (listagem e relatórios). Avisa pelo evento <see cref="Alterado"/>
/// sempre que algum critério muda. Padrão: ciclo atual, sem outros filtros.
/// </summary>
public partial class FiltrosViewModel : ObservableObject
{
    private readonly ICicloService _ciclos;
    private readonly ITipoRepositorio _tipos;
    private readonly IProjetoRepositorio _projetos;
    private readonly TimeProvider _relogio;
    private readonly DispatcherTimer? _atrasoBusca;
    private int _suspensoes;
    private int? _idCicloAtual;

    public FiltrosViewModel(
        ICicloService ciclos,
        ITipoRepositorio tipos,
        IProjetoRepositorio projetos,
        TimeProvider relogio,
        IMessenger mensageiro)
    {
        _ciclos = ciclos;
        _tipos = tipos;
        _projetos = projetos;
        _relogio = relogio;

        OpcoesPeriodo = Enum.GetValues<TipoPeriodo>().Select(p => new OpcaoPeriodo(p, PeriodoFiltro.Nome(p))).ToList();
        OpcoesRegistrado =
        [
            new(FiltroRegistrado.Todos, "Registradas e não registradas"),
            new(FiltroRegistrado.NaoRegistradas, "Não registradas"),
            new(FiltroRegistrado.Registradas, "Registradas"),
        ];
        foreach (var status in StatusAtividadeExtensoes.Todos)
        {
            var opcao = new OpcaoSelecionavel((int)status, status.Nome());
            opcao.PropertyChanged += AoMudarOpcao;
            OpcoesStatus.Add(opcao);
        }

#pragma warning disable MVVMTK0034 // valores iniciais sem disparar notificações
        _periodo = OpcoesPeriodo[0];
        _registrado = OpcoesRegistrado[0];
#pragma warning restore MVVMTK0034

        if (Application.Current?.Dispatcher is { } dispatcher)
        {
            _atrasoBusca = new DispatcherTimer(TimeSpan.FromMilliseconds(300), DispatcherPriority.Background, (_, _) =>
            {
                _atrasoBusca!.Stop();
                Notificar();
            }, dispatcher);
            _atrasoBusca.Stop();
        }

        mensageiro.Register<FiltrosViewModel, CicloAtualAlteradoMensagem>(this, static (vm, m) => vm.AoMudarCicloAtual(m.Ciclo));
    }

    /// <summary>Disparado quando qualquer filtro muda.</summary>
    public event EventHandler? Alterado;

    public IReadOnlyList<OpcaoPeriodo> OpcoesPeriodo { get; }

    public IReadOnlyList<OpcaoRegistrado> OpcoesRegistrado { get; }

    public ObservableCollection<OpcaoCiclo> OpcoesCiclo { get; } = [];

    public ObservableCollection<OpcaoSelecionavel> OpcoesProjeto { get; } = [];

    public ObservableCollection<OpcaoSelecionavel> OpcoesTipo { get; } = [];

    /// <summary>A fazer / Executando / Concluída (fixas).</summary>
    public ObservableCollection<OpcaoSelecionavel> OpcoesStatus { get; } = [];

    public ObservableCollection<ChipFiltro> Chips { get; } = [];

    [ObservableProperty]
    private string _texto = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(PeriodoPersonalizado))]
    private OpcaoPeriodo _periodo;

    [ObservableProperty]
    private DateTime? _dataInicio;

    [ObservableProperty]
    private DateTime? _dataFim;

    [ObservableProperty]
    private OpcaoCiclo? _ciclo;

    [ObservableProperty]
    private OpcaoRegistrado _registrado;

    public bool PeriodoPersonalizado => Periodo.Valor == TipoPeriodo.Personalizado;

    public string ResumoProjetos => Resumo("Projeto", OpcoesProjeto);

    public string ResumoTipos => Resumo("Tipo", OpcoesTipo);

    public string ResumoStatus => Resumo("Status", OpcoesStatus);

    /// <summary>Verdadeiro quando só o filtro padrão (ciclo atual) está aplicado.</summary>
    public bool EhPadrao =>
        Ciclo?.Id == _idCicloAtual
        && Periodo.Valor == TipoPeriodo.Todos
        && Registrado.Valor == FiltroRegistrado.Todos
        && string.IsNullOrWhiteSpace(Texto)
        && !OpcoesProjeto.Any(o => o.Selecionado)
        && !OpcoesTipo.Any(o => o.Selecionado)
        && !OpcoesStatus.Any(o => o.Selecionado);

    /// <summary>(Re)carrega as opções de ciclo, projeto e tipo, preservando o que estava selecionado.</summary>
    public void Carregar()
    {
        using (Suspender())
        {
            CarregarOpcoes();
        }

        AtualizarChips();
        OnPropertyChanged(nameof(ResumoProjetos));
        OnPropertyChanged(nameof(ResumoTipos));
        OnPropertyChanged(nameof(ResumoStatus));
        OnPropertyChanged(nameof(EhPadrao));
    }

    private void CarregarOpcoes()
    {
        _idCicloAtual = _ciclos.ObterAtual()?.Id;

        var cicloSelecionado = Ciclo;
        OpcoesCiclo.Clear();
        OpcoesCiclo.Add(new OpcaoCiclo(null, "Todos os ciclos"));
        foreach (var c in _ciclos.Listar())
        {
            OpcoesCiclo.Add(new OpcaoCiclo(c.Id, c.Atual ? $"{c.Nome} (atual)" : c.Nome));
        }

        Ciclo = cicloSelecionado is null
            ? OpcoesCiclo.FirstOrDefault(o => o.Id == _idCicloAtual) ?? OpcoesCiclo[0]
            : OpcoesCiclo.FirstOrDefault(o => o.Id == cicloSelecionado.Id) ?? OpcoesCiclo[0];

        var projetosMarcados = OpcoesProjeto.Where(o => o.Selecionado).Select(o => o.Id).ToHashSet();
        RecriarOpcoes(
            OpcoesProjeto,
            _projetos.Listar().Select(p => new OpcaoSelecionavel(p.Id, string.IsNullOrEmpty(p.Sigla) ? p.Nome : $"{p.Sigla} – {p.Nome}"))
                .Prepend(new OpcaoSelecionavel(null, Projeto.RotuloGeral)),
            projetosMarcados);

        var tiposMarcados = OpcoesTipo.Where(o => o.Selecionado).Select(o => o.Id).ToHashSet();
        RecriarOpcoes(OpcoesTipo, _tipos.Listar().Select(t => new OpcaoSelecionavel(t.Id, t.Nome)), tiposMarcados);
    }

    /// <summary>Critérios para o repositório.</summary>
    public FiltroAtividades CriarFiltro()
    {
        DateOnly? inicio, fim;
        if (Periodo.Valor == TipoPeriodo.Personalizado)
        {
            inicio = DataInicio is { } di ? DateOnly.FromDateTime(di) : null;
            fim = DataFim is { } df ? DateOnly.FromDateTime(df) : null;
        }
        else
        {
            (inicio, fim) = PeriodoFiltro.Calcular(Periodo.Valor, DateOnly.FromDateTime(_relogio.GetLocalNow().DateTime));
        }

        return new FiltroAtividades
        {
            CicloId = Ciclo?.Id,
            DataInicio = inicio,
            DataFim = fim,
            TipoIds = OpcoesTipo.Where(o => o.Selecionado && o.Id is not null).Select(o => o.Id!.Value).ToList(),
            ProjetoIds = OpcoesProjeto.Where(o => o.Selecionado && o.Id is not null).Select(o => o.Id!.Value).ToList(),
            IncluirGeral = OpcoesProjeto.Any(o => o.Selecionado && o.Id is null),
            Status = OpcoesStatus.Where(o => o.Selecionado).Select(o => (StatusAtividade)o.Id!.Value).ToList(),
            Registrado = Registrado.Valor switch
            {
                FiltroRegistrado.Registradas => true,
                FiltroRegistrado.NaoRegistradas => false,
                _ => null,
            },
            Texto = string.IsNullOrWhiteSpace(Texto) ? null : Texto.Trim(),
        };
    }

    /// <summary>Volta ao padrão: ciclo atual, sem outros filtros.</summary>
    [RelayCommand]
    public void Limpar()
    {
        using (Suspender())
        {
            Texto = string.Empty;
            Periodo = OpcoesPeriodo[0];
            DataInicio = null;
            DataFim = null;
            Registrado = OpcoesRegistrado[0];
            Ciclo = OpcoesCiclo.FirstOrDefault(o => o.Id == _idCicloAtual) ?? OpcoesCiclo.FirstOrDefault();
            foreach (var opcao in OpcoesProjeto.Concat(OpcoesTipo).Concat(OpcoesStatus))
            {
                opcao.Selecionado = false;
            }
        }

        Notificar();
    }

    /// <summary>
    /// Copia os critérios de outra barra de filtros (ex.: relatório → listagem), podendo restringir
    /// a um texto, um projeto ("Geral" com <paramref name="somenteGeral"/>) ou um tipo.
    /// </summary>
    public void CopiarDe(
        FiltrosViewModel origem,
        string? texto = null,
        int? projetoId = null,
        bool somenteGeral = false,
        int? tipoId = null)
    {
        using (Suspender())
        {
            CarregarOpcoes();

            Ciclo = OpcoesCiclo.FirstOrDefault(o => o.Id == origem.Ciclo?.Id) ?? OpcoesCiclo[0];
            Periodo = OpcoesPeriodo.First(p => p.Valor == origem.Periodo.Valor);
            DataInicio = origem.DataInicio;
            DataFim = origem.DataFim;
            Registrado = OpcoesRegistrado.First(o => o.Valor == origem.Registrado.Valor);
            Texto = texto ?? origem.Texto;

            var filtraProjeto = projetoId is not null || somenteGeral;
            foreach (var opcao in OpcoesProjeto)
            {
                opcao.Selecionado = filtraProjeto
                    ? (somenteGeral ? opcao.Id is null : opcao.Id == projetoId)
                    : origem.OpcoesProjeto.Any(o => o.Id == opcao.Id && o.Selecionado);
            }

            foreach (var opcao in OpcoesTipo)
            {
                opcao.Selecionado = tipoId is not null
                    ? opcao.Id == tipoId
                    : origem.OpcoesTipo.Any(o => o.Id == opcao.Id && o.Selecionado);
            }

            foreach (var opcao in OpcoesStatus)
            {
                opcao.Selecionado = origem.OpcoesStatus.Any(o => o.Id == opcao.Id && o.Selecionado);
            }
        }

        Notificar();
    }

    /// <summary>Aplica rapidamente "só não registradas do ciclo atual" (usado pelo indicador de pendências).</summary>
    public void MostrarSomenteNaoRegistradas()
    {
        using (Suspender())
        {
            Limpar();
            Registrado = OpcoesRegistrado.First(o => o.Valor == FiltroRegistrado.NaoRegistradas);
        }

        Notificar();
    }

    partial void OnTextoChanged(string value)
    {
        if (_suspensoes > 0)
        {
            return; // mudança em lote: quem suspendeu notifica no final
        }

        if (_atrasoBusca is null)
        {
            Notificar();
            return;
        }

        _atrasoBusca.Stop();
        _atrasoBusca.Start();
    }

    partial void OnPeriodoChanged(OpcaoPeriodo value)
    {
        if (value.Valor == TipoPeriodo.Personalizado && DataInicio is null && DataFim is null)
        {
            using (Suspender())
            {
                var hoje = _relogio.GetLocalNow().DateTime.Date;
                DataInicio = hoje.AddDays(-6);
                DataFim = hoje;
            }
        }

        Notificar();
    }

    partial void OnDataInicioChanged(DateTime? value) => NotificarSePersonalizado();

    partial void OnDataFimChanged(DateTime? value) => NotificarSePersonalizado();

    partial void OnCicloChanged(OpcaoCiclo? value) => Notificar();

    partial void OnRegistradoChanged(OpcaoRegistrado value) => Notificar();

    private void NotificarSePersonalizado()
    {
        if (PeriodoPersonalizado)
        {
            Notificar();
        }
    }

    private void AoMudarCicloAtual(Ciclo novoAtual)
    {
        var estavaNoAtual = Ciclo is null || Ciclo.Id == _idCicloAtual;
        Carregar();

        if (estavaNoAtual)
        {
            using (Suspender())
            {
                Ciclo = OpcoesCiclo.FirstOrDefault(o => o.Id == novoAtual.Id) ?? Ciclo;
            }
        }

        Notificar();
    }

    private void RecriarOpcoes(ObservableCollection<OpcaoSelecionavel> destino, IEnumerable<OpcaoSelecionavel> novas, HashSet<int?> marcados)
    {
        foreach (var antiga in destino)
        {
            antiga.PropertyChanged -= AoMudarOpcao;
        }

        destino.Clear();
        foreach (var opcao in novas)
        {
            opcao.Selecionado = marcados.Contains(opcao.Id);
            opcao.PropertyChanged += AoMudarOpcao;
            destino.Add(opcao);
        }
    }

    private void AoMudarOpcao(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(OpcaoSelecionavel.Selecionado))
        {
            Notificar();
        }
    }

    private void Notificar()
    {
        if (_suspensoes > 0)
        {
            return;
        }

        AtualizarChips();
        OnPropertyChanged(nameof(ResumoProjetos));
        OnPropertyChanged(nameof(ResumoTipos));
        OnPropertyChanged(nameof(ResumoStatus));
        OnPropertyChanged(nameof(EhPadrao));
        Alterado?.Invoke(this, EventArgs.Empty);
    }

    private void AtualizarChips()
    {
        Chips.Clear();

        if (Ciclo?.Id is not null)
        {
            Chips.Add(new ChipFiltro($"Ciclo: {Ciclo.Nome}", new RelayCommand(() => Ciclo = OpcoesCiclo[0])));
        }

        if (Periodo.Valor != TipoPeriodo.Todos)
        {
            var texto = Periodo.Valor == TipoPeriodo.Personalizado
                ? $"Período: {DataInicio:dd/MM} a {DataFim:dd/MM}"
                : $"Período: {Periodo.Nome}";
            Chips.Add(new ChipFiltro(texto, new RelayCommand(() => Periodo = OpcoesPeriodo[0])));
        }

        foreach (var projeto in OpcoesProjeto.Where(o => o.Selecionado))
        {
            Chips.Add(new ChipFiltro($"Projeto: {projeto.Nome}", new RelayCommand(() => projeto.Selecionado = false)));
        }

        foreach (var tipo in OpcoesTipo.Where(o => o.Selecionado))
        {
            Chips.Add(new ChipFiltro($"Tipo: {tipo.Nome}", new RelayCommand(() => tipo.Selecionado = false)));
        }

        foreach (var status in OpcoesStatus.Where(o => o.Selecionado))
        {
            Chips.Add(new ChipFiltro($"Status: {status.Nome}", new RelayCommand(() => status.Selecionado = false)));
        }

        if (Registrado.Valor != FiltroRegistrado.Todos)
        {
            Chips.Add(new ChipFiltro(Registrado.Nome, new RelayCommand(() => Registrado = OpcoesRegistrado[0])));
        }

        if (!string.IsNullOrWhiteSpace(Texto))
        {
            Chips.Add(new ChipFiltro($"Busca: \"{Texto.Trim()}\"", new RelayCommand(() => Texto = string.Empty)));
        }
    }

    private static string Resumo(string rotulo, IEnumerable<OpcaoSelecionavel> opcoes)
    {
        var marcadas = opcoes.Where(o => o.Selecionado).ToList();
        return marcadas.Count switch
        {
            0 => rotulo,
            1 => $"{rotulo}: {marcadas[0].Nome.Split(" – ")[0]}",
            _ => $"{rotulo} ({marcadas.Count})",
        };
    }

    private Suspensao Suspender() => new(this);

    /// <summary>Agrupa várias mudanças em uma única notificação.</summary>
    private readonly struct Suspensao : IDisposable
    {
        private readonly FiltrosViewModel _dono;

        public Suspensao(FiltrosViewModel dono)
        {
            _dono = dono;
            _dono._suspensoes++;
        }

        public void Dispose() => _dono._suspensoes--;
    }
}

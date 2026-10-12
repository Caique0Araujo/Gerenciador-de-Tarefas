using System.Text;
using Gerenciador_de_Atividades.Helpers;
using Gerenciador_de_Atividades.Models;
using Gerenciador_de_Atividades.Services;
using Gerenciador_de_Atividades.Views.Pages;
using Wpf.Ui;

namespace Gerenciador_de_Atividades.ViewModels.Pages;

/// <summary>Totalizadores por atividade, projeto e tipo, com os mesmos filtros da listagem (padrão: ciclo atual).</summary>
public partial class RelatoriosViewModel : ViewModelBase
{
    private readonly IRelatorioService _relatorios;
    private readonly AtividadesViewModel _paginaAtividades;
    private readonly INavigationService _navegacao;
    private readonly INotificacaoService _notificacao;
    private int _versaoCarga;

    public RelatoriosViewModel(
        IRelatorioService relatorios,
        FiltrosViewModel filtros,
        AtividadesViewModel paginaAtividades,
        INavigationService navegacao,
        INotificacaoService notificacao)
    {
        _relatorios = relatorios;
        _paginaAtividades = paginaAtividades;
        _navegacao = navegacao;
        _notificacao = notificacao;

        Filtros = filtros;
        Filtros.Alterado += async (_, _) => await RecarregarAsync();
    }

    public FiltrosViewModel Filtros { get; }

    [ObservableProperty]
    private IReadOnlyList<LinhaRelatorioAtividade> _porAtividade = [];

    [ObservableProperty]
    private IReadOnlyList<LinhaCategoriaViewModel> _porProjeto = [];

    [ObservableProperty]
    private IReadOnlyList<LinhaCategoriaViewModel> _porTipo = [];

    [ObservableProperty]
    private string _totalTexto = "00:00:00";

    [ObservableProperty]
    private string _totalMinutosTexto = "0 min";

    [ObservableProperty]
    private string _quantidadeTexto = "0";

    [ObservableProperty]
    private string _pendenteTexto = "00:00:00";

    [ObservableProperty]
    private string _diasTexto = "0";

    [ObservableProperty]
    private string _mediaTexto = "—";

    /// <summary>0 = por atividade, 1 = por projeto, 2 = por tipo.</summary>
    [ObservableProperty]
    private int _abaSelecionada;

    [ObservableProperty]
    private bool _semDados = true;

    protected override async void AoEntrar()
    {
        Filtros.Carregar();
        await RecarregarAsync();
    }

    public async Task RecarregarAsync()
    {
        var versao = ++_versaoCarga;
        var filtro = Filtros.CriarFiltro();

        try
        {
            var relatorio = await Task.Run(() => _relatorios.Gerar(filtro));
            if (versao != _versaoCarga)
            {
                return;
            }

            PorAtividade = relatorio.PorAtividade;
            var maiorProjeto = relatorio.PorProjeto.Select(l => l.TotalSegundos).DefaultIfEmpty().Max();
            PorProjeto = relatorio.PorProjeto.Select(l => new LinhaCategoriaViewModel(l, maiorProjeto)).ToList();
            var maiorTipo = relatorio.PorTipo.Select(l => l.TotalSegundos).DefaultIfEmpty().Max();
            PorTipo = relatorio.PorTipo.Select(l => new LinhaCategoriaViewModel(l, maiorTipo)).ToList();

            TotalTexto = Tempo.FormatarHHMMSS(relatorio.TotalSegundos);
            TotalMinutosTexto = $"{Tempo.MinutosArredondados(relatorio.TotalSegundos):N0} min";
            QuantidadeTexto = relatorio.Quantidade.ToString("N0", CultureInfo.CurrentCulture);
            PendenteTexto = Tempo.FormatarHHMMSS(relatorio.PendenteSegundos);
            DiasTexto = relatorio.DiasComLancamento.ToString(CultureInfo.CurrentCulture);
            MediaTexto = relatorio.DiasComLancamento == 0
                ? "—"
                : Tempo.FormatarHHMM(relatorio.TotalSegundos / relatorio.DiasComLancamento);
            SemDados = relatorio.Quantidade == 0;
        }
        catch (Exception ex)
        {
            Log.Erro("Falha ao gerar relatório.", ex);
            _notificacao.Erro($"Não foi possível gerar o relatório: {ex.Message}");
        }
    }

    // ---------------- Detalhamento (abre a listagem filtrada) ----------------

    [RelayCommand]
    private void AbrirAtividade(LinhaRelatorioAtividade? linha)
    {
        if (linha is not null)
        {
            AbrirListagem(texto: linha.Codigo ?? linha.Rotulo);
        }
    }

    [RelayCommand]
    private void AbrirProjeto(LinhaCategoriaViewModel? linha)
    {
        if (linha is not null)
        {
            AbrirListagem(projetoId: linha.Linha.Id, somenteGeral: linha.Linha.Id is null);
        }
    }

    [RelayCommand]
    private void AbrirTipo(LinhaCategoriaViewModel? linha)
    {
        if (linha is not null)
        {
            AbrirListagem(tipoId: linha.Linha.Id);
        }
    }

    private void AbrirListagem(string? texto = null, int? projetoId = null, bool somenteGeral = false, int? tipoId = null)
    {
        _paginaAtividades.Filtros.CopiarDe(Filtros, texto, projetoId, somenteGeral, tipoId);
        _navegacao.Navigate(typeof(AtividadesPage));
    }

    // ---------------- Copiar tabela ----------------

    /// <summary>Copia a aba atual como texto tabulado (cola direto no Excel).</summary>
    [RelayCommand]
    private void CopiarTabela()
    {
        var texto = new StringBuilder();

        if (AbaSelecionada == 0)
        {
            texto.AppendLine("Atividade\tProjeto\tTipo\tLançamentos\tTotal\tMinutos\tNão registrado\tPeríodo");
            foreach (var l in PorAtividade)
            {
                texto.AppendLine(string.Join('\t', l.Rotulo, l.ProjetoRotulo, l.TipoNome, l.Quantidade, l.TotalFormatado, l.TotalMinutos, l.PendenteFormatado, l.Periodo));
            }
        }
        else
        {
            var linhas = AbaSelecionada == 1 ? PorProjeto : PorTipo;
            texto.AppendLine(AbaSelecionada == 1 ? "Projeto\tLançamentos\tTotal\tMinutos\t%" : "Tipo\tLançamentos\tTotal\tMinutos\t%");
            foreach (var l in linhas.Select(x => x.Linha))
            {
                texto.AppendLine(string.Join('\t', l.Nome, l.Quantidade, l.TotalFormatado, l.TotalMinutos, l.PercentualFormatado));
            }
        }

        try
        {
            Clipboard.SetText(texto.ToString());
            _notificacao.Sucesso("Tabela copiada. Cole no Excel ou em outra planilha.", "Copiado");
        }
        catch (Exception ex)
        {
            Log.Aviso($"Falha ao copiar tabela: {ex.Message}");
        }
    }
}

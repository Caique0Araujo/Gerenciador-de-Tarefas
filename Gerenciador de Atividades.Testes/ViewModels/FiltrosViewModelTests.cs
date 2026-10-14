using CommunityToolkit.Mvvm.Messaging;
using Gerenciador_de_Atividades.Data.Repositorios;
using Gerenciador_de_Atividades.Services;
using Gerenciador_de_Atividades.Testes.Infra;
using Gerenciador_de_Atividades.ViewModels;

namespace Gerenciador_de_Atividades.Testes.ViewModels;

public class FiltrosViewModelTests : IDisposable
{
    private readonly BancoTemporario _bd = new();
    private readonly WeakReferenceMessenger _mensageiro = new();
    private readonly CicloService _ciclos;
    private readonly FiltrosViewModel _filtros;
    private readonly int _s42;
    private readonly int _s43;
    private int _notificacoes;

    public FiltrosViewModelTests()
    {
        _ciclos = new CicloService(new CicloRepositorio(_bd.Banco, _bd.Relogio), _mensageiro);
        _s42 = _ciclos.IniciarNovo("Sprint 42").Id;
        _s43 = _ciclos.IniciarNovo("Sprint 43").Id;

        _filtros = new FiltrosViewModel(
            _ciclos,
            new TipoRepositorio(_bd.Banco, _bd.Relogio),
            new ProjetoRepositorio(_bd.Banco, _bd.Relogio),
            _bd.Relogio,
            _mensageiro);
        _filtros.Carregar();
        _filtros.Alterado += (_, _) => _notificacoes++;
    }

    public void Dispose() => _bd.Dispose();

    [Fact]
    public void Padrao_EhOCicloAtualSemOutrosFiltros()
    {
        var filtro = _filtros.CriarFiltro();

        Assert.Equal(_s43, filtro.CicloId);
        Assert.Null(filtro.DataInicio);
        Assert.Null(filtro.Registrado);
        Assert.False(filtro.FiltraProjeto);
        Assert.True(_filtros.EhPadrao);
        Assert.Equal("Ciclo: Sprint 43 (atual)", Assert.Single(_filtros.Chips).Texto);
    }

    [Fact]
    public void MarcarProjetoEGeral_FiltraAmbos_ECriaChips()
    {
        _filtros.OpcoesProjeto.Single(o => o.Id is null).Selecionado = true;
        _filtros.OpcoesProjeto.Single(o => o.Nome.StartsWith("FSL")).Selecionado = true;

        var filtro = _filtros.CriarFiltro();

        Assert.True(filtro.IncluirGeral);
        Assert.Single(filtro.ProjetoIds!);
        Assert.Equal(2, _notificacoes);
        Assert.Equal(3, _filtros.Chips.Count);
        Assert.Equal("Projeto (2)", _filtros.ResumoProjetos);
        Assert.False(_filtros.EhPadrao);
    }

    [Fact]
    public void PeriodoEsteMes_CalculaDatas()
    {
        _filtros.Periodo = _filtros.OpcoesPeriodo.Single(p => p.Valor == Periodo.EsteMes);

        var filtro = _filtros.CriarFiltro();

        Assert.Equal(new DateOnly(2026, 10, 1), filtro.DataInicio);
        Assert.Equal(new DateOnly(2026, 10, 31), filtro.DataFim);
    }

    [Fact]
    public void RemoverChip_RemoveSoAqueleFiltro()
    {
        _filtros.Registrado = _filtros.OpcoesRegistrado.Single(o => o.Valor == FiltroRegistrado.NaoRegistradas);
        _filtros.Texto = "login";

        _filtros.Chips.Single(c => c.Texto.StartsWith("Busca")).Remover.Execute(null);

        var filtro = _filtros.CriarFiltro();
        Assert.Null(filtro.Texto);
        Assert.False(filtro.Registrado);
    }

    [Fact]
    public void Limpar_VoltaAoCicloAtual()
    {
        _filtros.Ciclo = _filtros.OpcoesCiclo[0]; // todos
        _filtros.Texto = "x";
        _filtros.OpcoesTipo[0].Selecionado = true;

        _filtros.Limpar();

        Assert.True(_filtros.EhPadrao);
        Assert.Equal(_s43, _filtros.CriarFiltro().CicloId);
    }

    [Fact]
    public void NovoCicloAtual_FiltroQueEstavaNoAtualAcompanha()
    {
        var s44 = _ciclos.IniciarNovo("Sprint 44").Id;

        Assert.Equal(s44, _filtros.CriarFiltro().CicloId);
    }

    [Fact]
    public void NovoCicloAtual_FiltroEmOutroCicloNaoMuda()
    {
        _filtros.Ciclo = _filtros.OpcoesCiclo.Single(o => o.Id == _s42);

        _ciclos.IniciarNovo("Sprint 44");

        Assert.Equal(_s42, _filtros.CriarFiltro().CicloId);
    }

    [Fact]
    public void SomenteNaoRegistradas_NotificaUmaVez()
    {
        _filtros.MostrarSomenteNaoRegistradas();

        Assert.Equal(1, _notificacoes);
        Assert.False(_filtros.CriarFiltro().Registrado);
        Assert.Equal(_s43, _filtros.CriarFiltro().CicloId);
    }

    [Fact]
    public void CopiarDe_LevaCriteriosERestringeAoProjeto()
    {
        var origem = new FiltrosViewModel(
            _ciclos,
            new TipoRepositorio(_bd.Banco, _bd.Relogio),
            new ProjetoRepositorio(_bd.Banco, _bd.Relogio),
            _bd.Relogio,
            _mensageiro);
        origem.Carregar();
        origem.Ciclo = origem.OpcoesCiclo.Single(o => o.Id == _s42);
        origem.Periodo = origem.OpcoesPeriodo.Single(p => p.Valor == Periodo.EsteMes);

        var fsl = _filtros.OpcoesProjeto.Single(o => o.Nome.StartsWith("FSL")).Id;
        _notificacoes = 0;
        _filtros.CopiarDe(origem, projetoId: fsl);

        var filtro = _filtros.CriarFiltro();
        Assert.Equal(_s42, filtro.CicloId);
        Assert.Equal(new DateOnly(2026, 10, 1), filtro.DataInicio);
        Assert.Equal(new[] { fsl!.Value }, filtro.ProjetoIds);
        Assert.False(filtro.IncluirGeral);
        Assert.Equal(1, _notificacoes);
    }

    [Fact]
    public void CopiarDe_SomenteGeralETexto()
    {
        _filtros.CopiarDe(_filtros, texto: "FSL-123", somenteGeral: true);

        var filtro = _filtros.CriarFiltro();
        Assert.True(filtro.IncluirGeral);
        Assert.Empty(filtro.ProjetoIds!);
        Assert.Equal("FSL-123", filtro.Texto);
    }

    [Fact]
    public void Status_FiltraECriaChip()
    {
        var executando = _filtros.OpcoesStatus.Single(o => o.Nome == "Executando");

        executando.Selecionado = true;

        Assert.Equal(new[] { Gerenciador_de_Atividades.Models.StatusAtividade.Executando }, _filtros.CriarFiltro().Status);
        Assert.Contains(_filtros.Chips, c => c.Texto == "Status: Executando");
        Assert.Equal("Status: Executando", _filtros.ResumoStatus);
        Assert.False(_filtros.EhPadrao);

        _filtros.Limpar();
        Assert.Empty(_filtros.CriarFiltro().Status!);
        Assert.True(_filtros.EhPadrao);
    }
}

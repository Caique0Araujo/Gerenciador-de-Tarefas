using CommunityToolkit.Mvvm.Messaging;
using Gerenciador_de_Atividades.Data.Repositorios;
using Gerenciador_de_Atividades.Models;
using Gerenciador_de_Atividades.Services;
using Gerenciador_de_Atividades.Testes.Infra;

namespace Gerenciador_de_Atividades.Testes.Services;

public class RelatorioServiceTests : IDisposable
{
    private readonly BancoTemporario _bd = new();
    private readonly AtividadeRepositorio _atividades;
    private readonly RelatorioService _servico;
    private readonly int _ciclo;
    private readonly int _outroCiclo;
    private readonly int _implementacao;
    private readonly int _reunioes;
    private readonly int _fsl;
    private readonly int _eg;

    public RelatorioServiceTests()
    {
        _atividades = new AtividadeRepositorio(_bd.Banco, _bd.Relogio);
        _servico = new RelatorioService(_atividades, new AgrupamentoService());

        var ciclos = new CicloService(new CicloRepositorio(_bd.Banco, _bd.Relogio), new WeakReferenceMessenger());
        _outroCiclo = ciclos.IniciarNovo("Sprint 42").Id;
        _ciclo = ciclos.IniciarNovo("Sprint 43").Id;
        var tipos = new TipoRepositorio(_bd.Banco, _bd.Relogio).Listar();
        _implementacao = tipos.Single(t => t.Nome == "Implementação").Id;
        _reunioes = tipos.Single(t => t.Nome == "Reuniões").Id;
        var projetos = new ProjetoRepositorio(_bd.Banco, _bd.Relogio);
        _fsl = projetos.ObterPorSigla("FSL")!.Id;
        _eg = projetos.ObterPorSigla("EG")!.Id;

        Lancar("FSL-123 – Ajuste login", 3600, _implementacao, _fsl, new DateOnly(2026, 10, 9));
        Lancar("FSL-123 – Testes", 5400, _implementacao, _fsl, new DateOnly(2026, 10, 12), registrado: true);
        Lancar("EG-7 – Relatório", 1800, _implementacao, _eg, new DateOnly(2026, 10, 12));
        Lancar("Daily", 900, _reunioes, null, new DateOnly(2026, 10, 12));
        Lancar("Daily ciclo anterior", 900, _reunioes, null, new DateOnly(2026, 9, 30), ciclo: _outroCiclo);
    }

    public void Dispose() => _bd.Dispose();

    private void Lancar(string descricao, int segundos, int tipo, int? projeto, DateOnly data, bool registrado = false, int? ciclo = null)
    {
        var atividade = new Atividade
        {
            Data = data,
            TipoId = tipo,
            ProjetoId = projeto,
            CicloId = ciclo ?? _ciclo,
            Descricao = descricao,
            DuracaoSegundos = segundos,
        };
        _atividades.Inserir(atividade);
        if (registrado)
        {
            _atividades.DefinirRegistrado([atividade.Id], true);
        }
    }

    [Fact]
    public void PorAtividade_SomaOMesmoCardEmUmaLinha()
    {
        var relatorio = _servico.Gerar(new FiltroAtividades { CicloId = _ciclo });

        var card = relatorio.PorAtividade[0];
        Assert.Equal("FSL-123", card.Codigo);
        Assert.Equal(2, card.Quantidade);
        Assert.Equal(9000, card.TotalSegundos);
        Assert.Equal("02:30:00", card.TotalFormatado);
        Assert.Equal(150, card.TotalMinutos);
        Assert.Equal(3600, card.PendenteSegundos);
        Assert.Equal("FSL", card.ProjetoRotulo);
        Assert.Equal("09/10 a 12/10", card.Periodo);
        Assert.Equal(3, relatorio.PorAtividade.Count);
    }

    [Fact]
    public void PorProjeto_IncluiGeral_ESomaIgualAoTotal()
    {
        var relatorio = _servico.Gerar(new FiltroAtividades { CicloId = _ciclo });

        Assert.Equal(new[] { "FalconSL", "Eagle Gestão", "Geral" }, relatorio.PorProjeto.Select(p => p.Nome));
        Assert.Null(relatorio.PorProjeto.Single(p => p.Nome == "Geral").Id);
        Assert.Equal(relatorio.TotalSegundos, relatorio.PorProjeto.Sum(p => p.TotalSegundos));
        Assert.Equal(1.0, relatorio.PorProjeto.Sum(p => p.Percentual), 3);
    }

    [Fact]
    public void PorTipo_ComPercentual()
    {
        var relatorio = _servico.Gerar(new FiltroAtividades { CicloId = _ciclo });

        var implementacao = relatorio.PorTipo[0];
        Assert.Equal("Implementação", implementacao.Nome);
        Assert.Equal(10800, implementacao.TotalSegundos);
        Assert.Equal(10800.0 / 11700, implementacao.Percentual, 3);
    }

    [Fact]
    public void Totais_RespeitamOFiltro()
    {
        var doCiclo = _servico.Gerar(new FiltroAtividades { CicloId = _ciclo });
        var todos = _servico.Gerar(new FiltroAtividades());

        Assert.Equal(4, doCiclo.Quantidade);
        Assert.Equal(11700, doCiclo.TotalSegundos);
        Assert.Equal(6300, doCiclo.PendenteSegundos);
        Assert.Equal(2, doCiclo.DiasComLancamento);
        Assert.Equal(5, todos.Quantidade);
    }

    [Fact]
    public void SemAtividades_RelatorioVazio()
    {
        var relatorio = _servico.Gerar(new FiltroAtividades { Texto = "inexistente" });

        Assert.Empty(relatorio.PorAtividade);
        Assert.Empty(relatorio.PorProjeto);
        Assert.Equal(0, relatorio.TotalSegundos);
    }
}

using CommunityToolkit.Mvvm.Messaging;
using Gerenciador_de_Atividades.Data.Repositorios;
using Gerenciador_de_Atividades.Models;
using Gerenciador_de_Atividades.Services;
using Gerenciador_de_Atividades.Testes.Infra;

namespace Gerenciador_de_Atividades.Testes.Services;

public class CicloServiceTests : IDisposable
{
    private readonly BancoTemporario _bd = new();
    private readonly WeakReferenceMessenger _mensageiro = new();
    private readonly List<CicloAtualAlteradoMensagem> _mensagens = [];
    private readonly CicloRepositorio _repositorio;
    private readonly CicloService _servico;

    public CicloServiceTests()
    {
        _repositorio = new CicloRepositorio(_bd.Banco, _bd.Relogio);
        _servico = new CicloService(_repositorio, _mensageiro);
        _mensageiro.Register<CicloAtualAlteradoMensagem>(this, (_, m) => _mensagens.Add(m));
    }

    public void Dispose() => _bd.Dispose();

    [Theory]
    [InlineData(null, "Sprint 1")]
    [InlineData("Sprint 42", "Sprint 43")]
    [InlineData("Sprint 09", "Sprint 10")]
    [InlineData("Sprint 99", "Sprint 100")]
    [InlineData("Sprint 7 - Final", "Sprint 8 - Final")]
    [InlineData("Ciclo 7 - Q4", "Ciclo 7 - Q5")] // regra: incrementa sempre o ÚLTIMO número
    [InlineData("Outubro", "Outubro 2")]
    public void SugerirNomeSeguinte(string? ultimo, string esperado)
    {
        Assert.Equal(esperado, CicloService.SugerirNomeSeguinte(ultimo, []));
    }

    [Fact]
    public void SugerirNomeSeguinte_PulaNomesJaUsados()
    {
        Assert.Equal("Sprint 45", CicloService.SugerirNomeSeguinte("Sprint 42", ["Sprint 42", "sprint 43", "Sprint 44"]));
    }

    [Fact]
    public void SugerirProximoNome_UsaOCicloMaisRecente()
    {
        _servico.IniciarNovo("Sprint 41");
        _bd.Relogio.Agora = _bd.Relogio.Agora.AddDays(1);
        _servico.IniciarNovo("Sprint 42");

        Assert.Equal("Sprint 43", _servico.SugerirProximoNome());
    }

    [Fact]
    public void IniciarNovo_TornaAtual_EAvisaQuemEstaOuvindo()
    {
        _servico.IniciarNovo("Sprint 42");
        var novo = _servico.IniciarNovo("  Sprint 43 ");

        Assert.Equal("Sprint 43", novo.Nome);
        Assert.Equal(novo.Id, _servico.ObterAtual()!.Id);
        Assert.Single(_servico.Listar(), c => c.Atual);
        Assert.Equal("Sprint 43", _mensagens.Last().Ciclo.Nome);
    }

    [Fact]
    public void IniciarNovo_ComNomeRepetido_Falha()
    {
        _servico.IniciarNovo("Sprint 42");

        Assert.Throws<InvalidOperationException>(() => _servico.IniciarNovo("sprint 42"));
    }

    [Fact]
    public void DefinirAtual_TrocaOAtualEAvisa()
    {
        var s42 = _servico.IniciarNovo("Sprint 42");
        _servico.IniciarNovo("Sprint 43");

        _servico.DefinirAtual(s42.Id);

        Assert.Equal(s42.Id, _servico.ObterAtual()!.Id);
        Assert.Equal("Sprint 42", _mensagens.Last().Ciclo.Nome);
    }

    [Fact]
    public void Renomear_CicloAtual_Avisa()
    {
        var ciclo = _servico.IniciarNovo("Sprnt 42");
        _mensagens.Clear();

        _servico.Renomear(ciclo.Id, "Sprint 42");

        Assert.Equal("Sprint 42", _repositorio.Obter(ciclo.Id)!.Nome);
        Assert.Equal("Sprint 42", Assert.Single(_mensagens).Ciclo.Nome);
    }

    [Fact]
    public void Excluir_CicloAtual_NaoEhPermitido()
    {
        var ciclo = _servico.IniciarNovo("Sprint 42");

        Assert.NotNull(_servico.MotivoParaNaoExcluir(ciclo.Id));
        Assert.Throws<InvalidOperationException>(() => _servico.Excluir(ciclo.Id));
    }

    [Fact]
    public void Excluir_CicloComAtividades_NaoEhPermitido()
    {
        var antigo = _servico.IniciarNovo("Sprint 42");
        _servico.IniciarNovo("Sprint 43");
        var tipo = new TipoRepositorio(_bd.Banco, _bd.Relogio).Listar().First();
        new AtividadeRepositorio(_bd.Banco, _bd.Relogio).Inserir(new Atividade
        {
            Data = new DateOnly(2026, 10, 1),
            TipoId = tipo.Id,
            CicloId = antigo.Id,
            Descricao = "Daily",
        });

        Assert.Contains("atividades", _servico.MotivoParaNaoExcluir(antigo.Id));
    }

    [Fact]
    public void Excluir_CicloAntigoSemAtividades_Funciona()
    {
        var antigo = _servico.IniciarNovo("Sprint 42");
        _servico.IniciarNovo("Sprint 43");

        Assert.Null(_servico.MotivoParaNaoExcluir(antigo.Id));
        _servico.Excluir(antigo.Id);
        Assert.Null(_repositorio.Obter(antigo.Id));
    }

    [Fact]
    public void ListarResumo_SomaQuantidadeETempo()
    {
        var ciclo = _servico.IniciarNovo("Sprint 42");
        _bd.Relogio.Agora = _bd.Relogio.Agora.AddDays(1);
        var vazio = _servico.IniciarNovo("Sprint 43");
        var tipo = new TipoRepositorio(_bd.Banco, _bd.Relogio).Listar().First();
        var atividades = new AtividadeRepositorio(_bd.Banco, _bd.Relogio);
        foreach (var segundos in new[] { 3600, 1800 })
        {
            atividades.Inserir(new Atividade
            {
                Data = new DateOnly(2026, 10, 1),
                TipoId = tipo.Id,
                CicloId = ciclo.Id,
                Descricao = "Daily",
                DuracaoSegundos = segundos,
            });
        }

        var resumo = _servico.ListarResumo();

        Assert.Equal(vazio.Id, resumo[0].Id);
        Assert.Equal(0, resumo[0].QuantidadeAtividades);
        Assert.Equal(2, resumo[1].QuantidadeAtividades);
        Assert.Equal(5400, resumo[1].TotalSegundos);
        Assert.Equal("01:30:00", resumo[1].TotalFormatado);
    }
}

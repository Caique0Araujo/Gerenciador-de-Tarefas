using Gerenciador_de_Atividades.Data.Repositorios;
using Gerenciador_de_Atividades.Models;
using Gerenciador_de_Atividades.Testes.Infra;
using Microsoft.Data.Sqlite;

namespace Gerenciador_de_Atividades.Testes.Data;

public class CadastrosRepositorioTests : IDisposable
{
    private readonly BancoTemporario _bd = new();
    private readonly TipoRepositorio _tipos;
    private readonly ProjetoRepositorio _projetos;
    private readonly CicloRepositorio _ciclos;
    private readonly ConfiguracaoRepositorio _configuracoes;
    private readonly AtividadeRepositorio _atividades;

    public CadastrosRepositorioTests()
    {
        _tipos = new TipoRepositorio(_bd.Banco, _bd.Relogio);
        _projetos = new ProjetoRepositorio(_bd.Banco, _bd.Relogio);
        _ciclos = new CicloRepositorio(_bd.Banco, _bd.Relogio);
        _configuracoes = new ConfiguracaoRepositorio(_bd.Banco, _bd.Relogio);
        _atividades = new AtividadeRepositorio(_bd.Banco, _bd.Relogio);
    }

    public void Dispose() => _bd.Dispose();

    // ---------------- Tipos ----------------

    [Fact]
    public void Tipo_InserirAtualizarEObter()
    {
        var tipo = new TipoAtividade { Nome = "Estudo", Cor = "#10B981", Ordem = 6 };
        var id = _tipos.Inserir(tipo);

        tipo.Nome = "Estudos";
        tipo.ExigeProjeto = true;
        _tipos.Atualizar(tipo);

        var salvo = _tipos.Obter(id)!;
        Assert.Equal("Estudos", salvo.Nome);
        Assert.True(salvo.ExigeProjeto);
        Assert.Equal(new DateTime(2026, 10, 12, 9, 30, 0), salvo.CriadoEm);
    }

    [Fact]
    public void Tipo_ListarSemInativos_OcultaDesativados()
    {
        var outros = _tipos.Listar().Single(t => t.Nome == "Outros");
        outros.Ativo = false;
        _tipos.Atualizar(outros);

        Assert.DoesNotContain(_tipos.Listar(incluirInativos: false), t => t.Nome == "Outros");
        Assert.Contains(_tipos.Listar(), t => t.Nome == "Outros");
    }

    [Fact]
    public void Tipo_AtualizarOrdem()
    {
        var tipos = _tipos.Listar();
        var outros = tipos.Single(t => t.Nome == "Outros");
        var melhorias = tipos.Single(t => t.Nome == "Melhorias");

        _tipos.AtualizarOrdem(new Dictionary<int, int> { [outros.Id] = 0, [melhorias.Id] = 99 });

        var ordenados = _tipos.Listar();
        Assert.Equal("Outros", ordenados.First().Nome);
        Assert.Equal("Melhorias", ordenados.Last().Nome);
    }

    [Fact]
    public void Tipo_NomeDuplicado_Falha()
    {
        Assert.Throws<SqliteException>(() => _tipos.Inserir(new TipoAtividade { Nome = "reuniões" }));
    }

    [Fact]
    public void Tipo_EmUso_NaoPodeSerExcluido()
    {
        var reunioes = _tipos.Listar().Single(t => t.Nome == "Reuniões");
        var cicloId = _ciclos.Inserir(new Ciclo { Nome = "Sprint 1", Atual = true });
        _atividades.Inserir(new Atividade { Data = new DateOnly(2026, 10, 12), TipoId = reunioes.Id, CicloId = cicloId, Descricao = "Daily" });

        Assert.True(_tipos.EmUso(reunioes.Id));
        Assert.Throws<SqliteException>(() => _tipos.Excluir(reunioes.Id));
    }

    [Fact]
    public void Tipo_SemUso_PodeSerExcluido()
    {
        var id = _tipos.Inserir(new TipoAtividade { Nome = "Temporário" });

        Assert.False(_tipos.EmUso(id));
        _tipos.Excluir(id);
        Assert.Null(_tipos.Obter(id));
    }

    // ---------------- Projetos ----------------

    [Fact]
    public void Projeto_SiglaDuplicada_Falha_MesmoComOutraCaixa()
    {
        Assert.Throws<SqliteException>(() => _projetos.Inserir(new Projeto { Nome = "Outro", Sigla = "fsl" }));
    }

    [Fact]
    public void Projeto_VariosSemSigla_Funciona()
    {
        _projetos.Inserir(new Projeto { Nome = "Interno A" });
        _projetos.Inserir(new Projeto { Nome = "Interno B", Sigla = "   " });

        var semSigla = _projetos.Listar().Where(p => p.Sigla is null).ToList();
        Assert.Equal(2, semSigla.Count);
        Assert.Equal("Interno A", semSigla[0].Rotulo);
    }

    [Fact]
    public void Projeto_SiglaEhGravadaEmMaiusculasSemEspacos()
    {
        var id = _projetos.Inserir(new Projeto { Nome = "Novo", Sigla = " nv p " });

        Assert.Equal("NVP", _projetos.Obter(id)!.Sigla);
    }

    [Fact]
    public void Projeto_ObterPorSigla_IgnoraMaiusculas()
    {
        Assert.Equal("FalconSL", _projetos.ObterPorSigla("fsl")!.Nome);
        Assert.Null(_projetos.ObterPorSigla("XYZ"));
    }

    [Theory]
    [InlineData(" fs l ", "FSL")]
    [InlineData("egw", "EGW")]
    [InlineData("", null)]
    [InlineData(null, null)]
    public void Projeto_NormalizarSigla(string? entrada, string? esperado)
    {
        Assert.Equal(esperado, ProjetoRepositorio.NormalizarSigla(entrada));
    }

    // ---------------- Ciclos ----------------

    [Fact]
    public void Ciclo_SemCiclos_NaoHaAtual()
    {
        Assert.Null(_ciclos.ObterAtual());
    }

    [Fact]
    public void Ciclo_InserirComoAtual_DesmarcaOAnterior()
    {
        var s42 = _ciclos.Inserir(new Ciclo { Nome = "Sprint 42", Atual = true });
        var s43 = _ciclos.Inserir(new Ciclo { Nome = "Sprint 43", Atual = true });

        Assert.Equal(s43, _ciclos.ObterAtual()!.Id);
        Assert.False(_ciclos.Obter(s42)!.Atual);
        Assert.Single(_ciclos.Listar(), c => c.Atual);
    }

    [Fact]
    public void Ciclo_DefinirAtual_MantemSomenteUm()
    {
        var s42 = _ciclos.Inserir(new Ciclo { Nome = "Sprint 42", Atual = true });
        _ciclos.Inserir(new Ciclo { Nome = "Sprint 43", Atual = true });

        _ciclos.DefinirAtual(s42);

        Assert.Equal(s42, _ciclos.ObterAtual()!.Id);
        Assert.Single(_ciclos.Listar(), c => c.Atual);
    }

    [Fact]
    public void Ciclo_ListarDoMaisRecenteParaOMaisAntigo()
    {
        _ciclos.Inserir(new Ciclo { Nome = "Sprint 1" });
        _bd.Relogio.Agora = _bd.Relogio.Agora.AddDays(14);
        _ciclos.Inserir(new Ciclo { Nome = "Sprint 2" });

        Assert.Equal(new[] { "Sprint 2", "Sprint 1" }, _ciclos.Listar().Select(c => c.Nome));
    }

    [Fact]
    public void Ciclo_RenomearEExcluir()
    {
        var id = _ciclos.Inserir(new Ciclo { Nome = "Sprnt 1" });
        _ciclos.Renomear(id, "Sprint 1");
        Assert.Equal("Sprint 1", _ciclos.Obter(id)!.Nome);

        Assert.False(_ciclos.EmUso(id));
        _ciclos.Excluir(id);
        Assert.Null(_ciclos.Obter(id));
    }

    // ---------------- Configurações ----------------

    [Fact]
    public void Configuracao_DefinirSobrescreveECria()
    {
        _configuracoes.Definir(ChavesConfiguracao.Tema, "Escuro");
        _configuracoes.Definir("Nova", "valor");

        Assert.Equal("Escuro", _configuracoes.Obter(ChavesConfiguracao.Tema));
        Assert.Equal("valor", _configuracoes.Obter("Nova"));
        Assert.Null(_configuracoes.Obter("Inexistente"));
    }
}

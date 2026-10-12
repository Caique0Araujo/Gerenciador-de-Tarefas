using Dapper;
using Gerenciador_de_Atividades.Data;
using Gerenciador_de_Atividades.Data.Repositorios;
using Gerenciador_de_Atividades.Models;
using Gerenciador_de_Atividades.Testes.Infra;

namespace Gerenciador_de_Atividades.Testes.Data;

public class MigradorTests : IDisposable
{
    private readonly BancoTemporario _bd = new();

    public void Dispose() => _bd.Dispose();

    [Fact]
    public void BancoNovo_TemTiposPadraoNaOrdemCerta_ESoImplementacaoExigeProjeto()
    {
        var tipos = new TipoRepositorio(_bd.Banco, _bd.Relogio).Listar();

        Assert.Equal(new[] { "Melhorias", "Impedimentos", "Implementação", "Reuniões", "Outros" }, tipos.Select(t => t.Nome));
        Assert.Equal("Implementação", Assert.Single(tipos, t => t.ExigeProjeto).Nome);
        Assert.All(tipos, t => Assert.True(t.Ativo));
    }

    [Fact]
    public void BancoNovo_TemProjetosPadraoComSiglas()
    {
        var projetos = new ProjetoRepositorio(_bd.Banco, _bd.Relogio).Listar();

        var esperado = new Dictionary<string, string>
        {
            ["Eagle Gestão"] = "EG",
            ["FalconSL"] = "FSL",
            ["Eagle Gestão WEB"] = "EGW",
            ["Supper Gestor IA"] = "SGI",
        };

        Assert.Equal(esperado.Count, projetos.Count);
        foreach (var projeto in projetos)
        {
            Assert.Equal(esperado[projeto.Nome], projeto.Sigla);
        }
    }

    [Fact]
    public void BancoNovo_TemConfiguracoesPadrao_ENenhumCiclo()
    {
        var configuracoes = new ConfiguracaoRepositorio(_bd.Banco, _bd.Relogio).ObterTodas();

        Assert.Equal("Sistema", configuracoes[ChavesConfiguracao.Tema]);
        Assert.Equal("1,2,3,4,5", configuracoes[ChavesConfiguracao.DiasUteis]);
        Assert.Equal(@"^([A-Za-z]+)-(\d+)", configuracoes[ChavesConfiguracao.PadraoCodigoCard]);
        Assert.Empty(new CicloRepositorio(_bd.Banco, _bd.Relogio).Listar());
    }

    [Fact]
    public void ExecutarNovamente_NaoReaplicaNemDuplicaDados()
    {
        var aplicadas = _bd.Migrador.Executar();

        Assert.Equal(0, aplicadas);
        Assert.Equal(5, new TipoRepositorio(_bd.Banco, _bd.Relogio).Listar().Count);
        Assert.Equal(Migrador.CarregarScriptsEmbutidos().Max(s => s.Versao), _bd.Migrador.VersaoAtual());
    }

    [Fact]
    public void ScriptNovo_EhAplicadoAutomaticamente()
    {
        var scripts = Migrador.CarregarScriptsEmbutidos()
            .Append(new ScriptMigracao(999, "Teste", "CREATE TABLE TabelaDeTeste (Id INTEGER PRIMARY KEY);"));

        var aplicadas = _bd.Migrador.Executar(scripts);

        Assert.Equal(1, aplicadas);
        Assert.Equal(999, _bd.Migrador.VersaoAtual());
        Assert.True(ExisteTabela("TabelaDeTeste"));
    }

    [Fact]
    public void ScriptComErro_DesfazTudoENaoRegistraVersao()
    {
        var scripts = new[]
        {
            new ScriptMigracao(998, "ComErro", "CREATE TABLE Parcial (Id INTEGER); SELECT * FROM TabelaQueNaoExiste;"),
        };

        Assert.Throws<InvalidOperationException>(() => _bd.Migrador.Executar(scripts));
        Assert.False(ExisteTabela("Parcial"));
        Assert.NotEqual(998, _bd.Migrador.VersaoAtual());
    }

    private bool ExisteTabela(string nome)
    {
        using var conexao = _bd.Banco.AbrirConexao();
        return conexao.ExecuteScalar<long>(
            "SELECT COUNT(*) FROM sqlite_master WHERE type = 'table' AND name = @nome", new { nome }) == 1;
    }
}

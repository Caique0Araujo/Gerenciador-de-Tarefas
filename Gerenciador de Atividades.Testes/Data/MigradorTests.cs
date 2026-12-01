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

    [Fact]
    public void Migracao004_HojeFicaAFazer_AnterioresConcluidas_OrdemPelaMaisRecente()
    {
        var caminho = Path.Combine(Path.GetTempPath(), $"gerenciador_teste_{Guid.NewGuid():N}.db");
        var banco = new Banco(caminho);
        var migrador = new Migrador(banco);
        var scripts = Migrador.CarregarScriptsEmbutidos();
        var hoje = DateTime.Now.ToString("yyyy-MM-dd");
        var ontem = DateTime.Now.AddDays(-1).ToString("yyyy-MM-dd");

        try
        {
            migrador.Executar(scripts.Where(s => s.Versao < 4));
            using (var conexao = banco.AbrirConexao())
            {
                conexao.Execute("INSERT INTO Ciclo (Nome, Atual, CriadoEm) VALUES ('Sprint 1', 1, '2026-10-01 08:00:00')");
                const string inserir = """
                    INSERT INTO Atividade (Data, TipoId, Descricao, CicloId, CriadoEm, AlteradoEm)
                    VALUES (@Data, (SELECT MIN(Id) FROM TipoAtividade), @Descricao, (SELECT Id FROM Ciclo), '2026-10-01 08:00:00', '2026-10-01 08:00:00')
                    """;
                conexao.Execute(inserir, new[]
                {
                    new { Data = ontem, Descricao = "Ontem 1" },
                    new { Data = hoje, Descricao = "Hoje 1" },
                    new { Data = hoje, Descricao = "Hoje 2" },
                    new { Data = ontem, Descricao = "Ontem 2" },
                });
            }

            migrador.Executar(scripts);

            using var leitura = banco.AbrirConexao();
            var linhas = leitura.Query<(string Descricao, long Status, long Ordem)>(
                "SELECT Descricao, Status, Ordem FROM Atividade").ToDictionary(l => l.Descricao);

            Assert.Equal((long)StatusAtividade.AFazer, linhas["Hoje 1"].Status);
            Assert.Equal((long)StatusAtividade.AFazer, linhas["Hoje 2"].Status);
            Assert.Equal((long)StatusAtividade.Concluida, linhas["Ontem 1"].Status);
            Assert.Equal((long)StatusAtividade.Concluida, linhas["Ontem 2"].Status);

            // Mais recente (maior Id) primeiro dentro do dia, como a listagem mostrava antes.
            Assert.True(linhas["Hoje 2"].Ordem < linhas["Hoje 1"].Ordem);
            Assert.True(linhas["Ontem 2"].Ordem < linhas["Ontem 1"].Ordem);
        }
        finally
        {
            Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
            try
            {
                File.Delete(caminho);
            }
            catch (IOException)
            {
                // arquivo temporário
            }
        }
    }

    [Fact]
    public void Migracao007_DataFicaOpcional_MantendoDadosIdsCronometroEContador()
    {
        var caminho = Path.Combine(Path.GetTempPath(), $"gerenciador_teste_{Guid.NewGuid():N}.db");
        var banco = new Banco(caminho);
        var migrador = new Migrador(banco);
        var scripts = Migrador.CarregarScriptsEmbutidos();

        try
        {
            migrador.Executar(scripts.Where(s => s.Versao < 7));
            using (var conexao = banco.AbrirConexao())
            {
                conexao.Execute("INSERT INTO Ciclo (Nome, Atual, CriadoEm) VALUES ('Sprint 1', 1, '2026-10-01 08:00:00')");
                const string inserir = """
                    INSERT INTO Atividade (Data, TipoId, Descricao, CicloId, Subtarefas, Status, Ordem, CriadoEm, AlteradoEm)
                    VALUES (@Data, (SELECT MIN(Id) FROM TipoAtividade), @Descricao, (SELECT Id FROM Ciclo), @Subtarefas, 1, @Ordem,
                            '2026-10-01 08:00:00', '2026-10-01 08:00:00')
                    """;
                conexao.Execute(inserir, new[]
                {
                    new { Data = "2026-10-12", Descricao = "A", Subtarefas = (string?)"[{\"Texto\":\"x\",\"Concluida\":true}]", Ordem = 3 },
                    new { Data = "2026-10-12", Descricao = "B", Subtarefas = (string?)null, Ordem = 0 },
                    new { Data = "2026-10-13", Descricao = "C (será apagada)", Subtarefas = (string?)null, Ordem = 0 },
                });
                conexao.Execute("DELETE FROM Atividade WHERE Descricao LIKE 'C%'"); // maior Id já usado = 3
                conexao.Execute("INSERT INTO Cronometro (Id, AtividadeId, IniciadoEm) VALUES (1, 1, '2026-10-12 09:00:00')");
            }

            migrador.Executar(scripts);

            using var leitura = banco.AbrirConexao();
            var linhas = leitura.Query<(long Id, string Descricao, string? Subtarefas, long Status, long Ordem)>(
                "SELECT Id, Descricao, Subtarefas, Status, Ordem FROM Atividade ORDER BY Id").ToList();
            Assert.Equal([(1L, "A"), (2L, "B")], linhas.Select(l => (l.Id, l.Descricao)));
            Assert.Contains("Concluida", linhas[0].Subtarefas);
            Assert.Equal(3, linhas[0].Ordem);
            Assert.Equal(1, linhas[0].Status);

            // O cronômetro em andamento sobrevive à troca da tabela (ON DELETE CASCADE).
            Assert.Equal(1, leitura.ExecuteScalar<long>("SELECT AtividadeId FROM Cronometro"));

            // Agora aceita atividade sem data, e o Id novo não reaproveita o 3 apagado.
            var novoId = leitura.ExecuteScalar<long>("""
                INSERT INTO Atividade (Data, TipoId, Descricao, CicloId, CriadoEm, AlteradoEm)
                VALUES (NULL, (SELECT MIN(Id) FROM TipoAtividade), 'Sem data', (SELECT Id FROM Ciclo), 'x', 'x');
                SELECT last_insert_rowid();
                """);
            Assert.Equal(4, novoId);

            // Chave estrangeira do cronômetro continua valendo: apagar a atividade apaga o cronômetro.
            leitura.Execute("DELETE FROM Atividade WHERE Id = 1");
            Assert.Equal(0, leitura.ExecuteScalar<long>("SELECT COUNT(*) FROM Cronometro"));
        }
        finally
        {
            Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
            try
            {
                File.Delete(caminho);
            }
            catch (IOException)
            {
                // arquivo temporário
            }
        }
    }
}

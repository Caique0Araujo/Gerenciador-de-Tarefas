using System.Diagnostics;
using CommunityToolkit.Mvvm.Messaging;
using Dapper;
using Gerenciador_de_Atividades.Data;
using Gerenciador_de_Atividades.Data.Repositorios;
using Gerenciador_de_Atividades.Models;
using Gerenciador_de_Atividades.Services;
using Gerenciador_de_Atividades.Testes.Infra;

namespace Gerenciador_de_Atividades.Testes.Data;

/// <summary>Tarefa 21: o app precisa continuar rápido com um volume grande de atividades (~5.000).</summary>
[Trait("Categoria", "Desempenho")]
public class DesempenhoTests : IDisposable
{
    private const int Quantidade = 5000;
    private readonly BancoTemporario _bd = new();
    private readonly int _cicloAtual;

    public DesempenhoTests()
    {
        var ciclos = new CicloService(new CicloRepositorio(_bd.Banco, _bd.Relogio), new WeakReferenceMessenger());
        var cicloIds = Enumerable.Range(1, 10).Select(i => ciclos.IniciarNovo($"Sprint {i}").Id).ToList();
        _cicloAtual = cicloIds[^1];

        var tipos = new TipoRepositorio(_bd.Banco, _bd.Relogio).Listar();
        var implementacao = tipos.Single(t => t.ExigeProjeto).Id;
        var outros = tipos.Where(t => !t.ExigeProjeto).Select(t => t.Id).ToList();
        var projetos = new ProjetoRepositorio(_bd.Banco, _bd.Relogio).Listar();
        var aleatorio = new Random(42);

        // Inserção em lote numa única transação (rápida), só para preparar o cenário.
        using var conexao = _bd.Banco.AbrirConexao();
        using var transacao = conexao.BeginTransaction();
        for (var i = 0; i < Quantidade; i++)
        {
            var card = aleatorio.Next(3) > 0;
            var projeto = projetos[aleatorio.Next(projetos.Count)];
            conexao.Execute(
                """
                INSERT INTO Atividade (Data, TipoId, ProjetoId, Descricao, DuracaoSegundos, CicloId, Registrado, CriadoEm, AlteradoEm)
                VALUES (@Data, @TipoId, @ProjetoId, @Descricao, @Duracao, @CicloId, @Registrado, '2026-10-12 09:00:00', '2026-10-12 09:00:00')
                """,
                new
                {
                    Data = FormatoBanco.Data(new DateOnly(2026, 1, 1).AddDays(i % 280)),
                    TipoId = card ? implementacao : outros[aleatorio.Next(outros.Count)],
                    ProjetoId = card ? projeto.Id : (int?)null,
                    Descricao = card ? $"{projeto.Sigla ?? "X"}-{aleatorio.Next(1, 400)} – Tarefa {i}" : $"Reunião {aleatorio.Next(1, 30)}",
                    Duracao = aleatorio.Next(5, 240) * 60,
                    CicloId = cicloIds[i * cicloIds.Count / Quantidade],
                    Registrado = aleatorio.Next(2),
                },
                transacao);
        }

        transacao.Commit();
    }

    public void Dispose() => _bd.Dispose();

    [Fact]
    public void ListarTodas_EmMenosDeUmSegundo()
    {
        var repositorio = new AtividadeRepositorio(_bd.Banco, _bd.Relogio);
        repositorio.Listar(new FiltroAtividades { CicloId = _cicloAtual }); // aquece

        var cronometro = Stopwatch.StartNew();
        var todas = repositorio.Listar(new FiltroAtividades());
        cronometro.Stop();

        Assert.Equal(Quantidade, todas.Count);
        Assert.True(cronometro.ElapsedMilliseconds < 1000, $"Listagem levou {cronometro.ElapsedMilliseconds} ms");
    }

    [Fact]
    public void BuscaPorTexto_EmMenosDeMeioSegundo()
    {
        var repositorio = new AtividadeRepositorio(_bd.Banco, _bd.Relogio);

        var cronometro = Stopwatch.StartNew();
        var resultado = repositorio.Listar(new FiltroAtividades { Texto = "FSL-1" });
        cronometro.Stop();

        Assert.NotEmpty(resultado);
        Assert.True(cronometro.ElapsedMilliseconds < 500, $"Busca levou {cronometro.ElapsedMilliseconds} ms");
    }

    [Fact]
    public void RelatorioDeTudo_EmMenosDeUmSegundoEMeio()
    {
        var servico = new RelatorioService(new AtividadeRepositorio(_bd.Banco, _bd.Relogio), new AgrupamentoService());

        var cronometro = Stopwatch.StartNew();
        var relatorio = servico.Gerar(new FiltroAtividades());
        cronometro.Stop();

        Assert.Equal(Quantidade, relatorio.Quantidade);
        Assert.Equal(relatorio.TotalSegundos, relatorio.PorProjeto.Sum(p => p.TotalSegundos));
        Assert.True(cronometro.ElapsedMilliseconds < 1500, $"Relatório levou {cronometro.ElapsedMilliseconds} ms");
    }
}

using Gerenciador_de_Atividades.Data.Repositorios;
using Gerenciador_de_Atividades.Models;
using Gerenciador_de_Atividades.Testes.Infra;

namespace Gerenciador_de_Atividades.Testes.Data;

public class AtividadeRepositorioTests : IDisposable
{
    private readonly BancoTemporario _bd = new();
    private readonly AtividadeRepositorio _repo;
    private readonly int _implementacao;
    private readonly int _reunioes;
    private readonly int _fsl;
    private readonly int _eg;
    private readonly int _cicloAtual;
    private readonly int _cicloAnterior;

    public AtividadeRepositorioTests()
    {
        _repo = new AtividadeRepositorio(_bd.Banco, _bd.Relogio);

        var tipos = new TipoRepositorio(_bd.Banco, _bd.Relogio).Listar();
        _implementacao = tipos.Single(t => t.Nome == "Implementação").Id;
        _reunioes = tipos.Single(t => t.Nome == "Reuniões").Id;

        var projetos = new ProjetoRepositorio(_bd.Banco, _bd.Relogio);
        _fsl = projetos.ObterPorSigla("FSL")!.Id;
        _eg = projetos.ObterPorSigla("EG")!.Id;

        var ciclos = new CicloRepositorio(_bd.Banco, _bd.Relogio);
        _cicloAnterior = ciclos.Inserir(new Ciclo { Nome = "Sprint 42" });
        _cicloAtual = ciclos.Inserir(new Ciclo { Nome = "Sprint 43", Atual = true });
    }

    public void Dispose() => _bd.Dispose();

    private Atividade Nova(
        string descricao,
        DateOnly? data = null,
        int? tipo = null,
        int? projeto = null,
        int? ciclo = null,
        int segundos = 3600,
        string? observacoes = null)
    {
        var atividade = new Atividade
        {
            Data = data ?? new DateOnly(2026, 10, 12),
            TipoId = tipo ?? _reunioes,
            ProjetoId = projeto,
            Descricao = descricao,
            DuracaoSegundos = segundos,
            CicloId = ciclo ?? _cicloAtual,
            Observacoes = observacoes,
        };
        _repo.Inserir(atividade);
        return atividade;
    }

    [Fact]
    public void Inserir_EObter_TrazDadosDeTipoProjetoECiclo()
    {
        var a = Nova("FSL-123 – Ajuste login", tipo: _implementacao, projeto: _fsl, segundos: 16320, observacoes: "Revisar com o time");

        var salvo = _repo.Obter(a.Id)!;

        Assert.Equal(new DateOnly(2026, 10, 12), salvo.Data);
        Assert.Equal("FSL-123 – Ajuste login", salvo.Descricao);
        Assert.Equal(16320, salvo.DuracaoSegundos);
        Assert.Equal("Implementação", salvo.TipoNome);
        Assert.Equal("FalconSL", salvo.ProjetoNome);
        Assert.Equal("FSL", salvo.ProjetoRotulo);
        Assert.Equal("Sprint 43", salvo.CicloNome);
        Assert.Equal("Revisar com o time", salvo.Observacoes);
        Assert.False(salvo.Registrado);
        Assert.Null(salvo.DataRegistro);
    }

    [Fact]
    public void SemProjeto_RotuloEhGeral()
    {
        var a = Nova("Daily");

        var salvo = _repo.Obter(a.Id)!;

        Assert.Null(salvo.ProjetoId);
        Assert.Equal("Geral", salvo.ProjetoRotulo);
    }

    [Fact]
    public void Atualizar_AlteraCampos()
    {
        var a = Nova("Daily");
        a.Descricao = "Planning";
        a.DuracaoSegundos = 7200;
        a.Data = new DateOnly(2026, 10, 13);
        a.Observacoes = "  ";

        _repo.Atualizar(a);

        var salvo = _repo.Obter(a.Id)!;
        Assert.Equal("Planning", salvo.Descricao);
        Assert.Equal(7200, salvo.DuracaoSegundos);
        Assert.Equal(new DateOnly(2026, 10, 13), salvo.Data);
        Assert.Null(salvo.Observacoes);
    }

    [Fact]
    public void Excluir_VariasERestaurar_MantemOMesmoId()
    {
        var a1 = Nova("Daily");
        var a2 = Nova("Planning");
        var copia = _repo.Obter(a1.Id)!;

        _repo.Excluir([a1.Id, a2.Id]);
        Assert.Empty(_repo.Listar(new FiltroAtividades()));

        _repo.Restaurar(copia);
        var restaurada = _repo.Obter(a1.Id)!;
        Assert.Equal("Daily", restaurada.Descricao);
        Assert.Equal(copia.CriadoEm, restaurada.CriadoEm);
    }

    [Fact]
    public void DefinirRegistrado_GravaELimpaDataRegistro()
    {
        var a = Nova("Daily");

        _repo.DefinirRegistrado([a.Id], true);
        var registrada = _repo.Obter(a.Id)!;
        Assert.True(registrada.Registrado);
        Assert.Equal(new DateTime(2026, 10, 12, 9, 30, 0), registrada.DataRegistro);

        _repo.DefinirRegistrado([a.Id], false);
        var pendente = _repo.Obter(a.Id)!;
        Assert.False(pendente.Registrado);
        Assert.Null(pendente.DataRegistro);
    }

    [Fact]
    public void Listar_OrdenaDaMaisRecenteParaAMaisAntiga()
    {
        Nova("Antiga", data: new DateOnly(2026, 10, 1));
        Nova("Nova", data: new DateOnly(2026, 10, 12));
        Nova("Meio", data: new DateOnly(2026, 10, 5));

        Assert.Equal(new[] { "Nova", "Meio", "Antiga" }, _repo.Listar(new FiltroAtividades()).Select(a => a.Descricao));
    }

    [Fact]
    public void Filtro_PorCiclo()
    {
        Nova("Do ciclo atual");
        Nova("Do ciclo anterior", ciclo: _cicloAnterior);

        var resultado = _repo.Listar(new FiltroAtividades { CicloId = _cicloAtual });

        Assert.Equal("Do ciclo atual", Assert.Single(resultado).Descricao);
        Assert.Equal(2, _repo.Listar(new FiltroAtividades { CicloId = null }).Count);
    }

    [Fact]
    public void Filtro_PorPeriodo_IncluiOsLimites()
    {
        Nova("Dia 9", data: new DateOnly(2026, 10, 9));
        Nova("Dia 10", data: new DateOnly(2026, 10, 10));
        Nova("Dia 11", data: new DateOnly(2026, 10, 11));
        Nova("Dia 12", data: new DateOnly(2026, 10, 12));

        var resultado = _repo.Listar(new FiltroAtividades
        {
            DataInicio = new DateOnly(2026, 10, 10),
            DataFim = new DateOnly(2026, 10, 11),
        });

        Assert.Equal(new[] { "Dia 11", "Dia 10" }, resultado.Select(a => a.Descricao));
    }

    [Fact]
    public void Filtro_PorTipos()
    {
        Nova("Daily");
        Nova("FSL-1 – Tela", tipo: _implementacao, projeto: _fsl);

        var resultado = _repo.Listar(new FiltroAtividades { TipoIds = [_implementacao] });

        Assert.Equal("FSL-1 – Tela", Assert.Single(resultado).Descricao);
    }

    [Fact]
    public void Filtro_PorProjeto_GeralEAmbos()
    {
        Nova("Daily");
        Nova("FSL-1 – Tela", tipo: _implementacao, projeto: _fsl);
        Nova("EG-7 – Relatório", tipo: _implementacao, projeto: _eg);

        var soFsl = _repo.Listar(new FiltroAtividades { ProjetoIds = [_fsl] });
        var soGeral = _repo.Listar(new FiltroAtividades { IncluirGeral = true });
        var fslEGeral = _repo.Listar(new FiltroAtividades { ProjetoIds = [_fsl], IncluirGeral = true });

        Assert.Equal("FSL-1 – Tela", Assert.Single(soFsl).Descricao);
        Assert.Equal("Daily", Assert.Single(soGeral).Descricao);
        Assert.Equal(2, fslEGeral.Count);
        Assert.DoesNotContain(fslEGeral, a => a.ProjetoId == _eg);
    }

    [Fact]
    public void Filtro_PorRegistrado()
    {
        var registrada = Nova("Registrada");
        Nova("Pendente");
        _repo.DefinirRegistrado([registrada.Id], true);

        Assert.Equal("Registrada", Assert.Single(_repo.Listar(new FiltroAtividades { Registrado = true })).Descricao);
        Assert.Equal("Pendente", Assert.Single(_repo.Listar(new FiltroAtividades { Registrado = false })).Descricao);
    }

    [Fact]
    public void Filtro_PorTexto_BuscaNaDescricaoENasObservacoes_SemDiferenciarMaiusculas()
    {
        Nova("FSL-123 – Ajuste LOGIN", tipo: _implementacao, projeto: _fsl);
        Nova("Daily", observacoes: "falamos sobre o login novo");
        Nova("Planning");

        var resultado = _repo.Listar(new FiltroAtividades { Texto = "login" });

        Assert.Equal(2, resultado.Count);
    }

    [Fact]
    public void Filtro_PorTexto_TrataCaracteresEspeciaisComoTextoLiteral()
    {
        Nova("Cobertura de 100% dos testes");
        Nova("Cobertura de 1000 testes");

        var resultado = _repo.Listar(new FiltroAtividades { Texto = "100%" });

        Assert.Equal("Cobertura de 100% dos testes", Assert.Single(resultado).Descricao);
    }

    [Fact]
    public void Filtro_Combinado()
    {
        var alvo = Nova("FSL-9 – Bug", tipo: _implementacao, projeto: _fsl, data: new DateOnly(2026, 10, 12));
        Nova("FSL-8 – Bug antigo", tipo: _implementacao, projeto: _fsl, data: new DateOnly(2026, 9, 1));
        var registrada = Nova("FSL-7 – Bug registrado", tipo: _implementacao, projeto: _fsl, data: new DateOnly(2026, 10, 12));
        _repo.DefinirRegistrado([registrada.Id], true);

        var resultado = _repo.Listar(new FiltroAtividades
        {
            CicloId = _cicloAtual,
            ProjetoIds = [_fsl],
            Registrado = false,
            DataInicio = new DateOnly(2026, 10, 6),
            DataFim = new DateOnly(2026, 10, 12),
        });

        Assert.Equal(alvo.Id, Assert.Single(resultado).Id);
    }

    [Fact]
    public void ListarDescricoesRecentes_TrazAUltimaDeCadaDescricao()
    {
        Nova("Daily", data: new DateOnly(2026, 10, 9));
        Nova("Planning", data: new DateOnly(2026, 10, 9));
        var ultimaDaily = Nova("daily ", data: new DateOnly(2026, 10, 12));

        var sugestoes = _repo.ListarDescricoesRecentes();

        Assert.Equal(2, sugestoes.Count);
        Assert.Equal(ultimaDaily.Id, sugestoes[0].Id);
        Assert.Equal("daily", sugestoes[0].Descricao);
    }

    // ---------------- Tempo previsto, status e ordem manual (tarefas 34 e 35) ----------------

    [Fact]
    public void TempoPrevistoEStatus_SaoGravadosEAtualizados()
    {
        var a = new Atividade
        {
            Data = new DateOnly(2026, 10, 12),
            TipoId = _reunioes,
            Descricao = "Planning",
            CicloId = _cicloAtual,
            TempoPrevistoSegundos = 7200,
            Status = StatusAtividade.AFazer,
        };
        _repo.Inserir(a);

        var salvo = _repo.Obter(a.Id)!;
        Assert.Equal(7200, salvo.TempoPrevistoSegundos);
        Assert.Equal(StatusAtividade.AFazer, salvo.Status);

        salvo.TempoPrevistoSegundos = null;
        salvo.Status = StatusAtividade.Concluida;
        _repo.Atualizar(salvo);

        var atualizado = _repo.Obter(a.Id)!;
        Assert.Null(atualizado.TempoPrevistoSegundos);
        Assert.Equal(StatusAtividade.Concluida, atualizado.Status);
    }

    [Fact]
    public void DefinirStatus_EFiltroPorStatus()
    {
        var a = Nova("A");
        var b = Nova("B");
        Nova("C");

        _repo.DefinirStatus([a.Id, b.Id], StatusAtividade.Executando);

        var executando = _repo.Listar(new FiltroAtividades { Status = [StatusAtividade.Executando] });
        Assert.Equal(new[] { "B", "A" }, executando.Select(x => x.Descricao));
        Assert.Single(_repo.Listar(new FiltroAtividades { Status = [StatusAtividade.AFazer] }));
        Assert.Equal(3, _repo.Listar(new FiltroAtividades { Status = [] }).Count);
    }

    [Fact]
    public void NovaAtividade_EntraNoTopoDoDia()
    {
        var dia = new DateOnly(2026, 10, 12);
        var primeira = Nova("Primeira", dia);
        var segunda = Nova("Segunda", dia);
        Nova("Outro dia", dia.AddDays(-1));

        Assert.Equal(new[] { segunda.Id, primeira.Id }, _repo.ListarIdsDoDia(dia));
        Assert.Equal(new[] { "Segunda", "Primeira", "Outro dia" }, _repo.Listar(new FiltroAtividades()).Select(x => x.Descricao));
    }

    [Fact]
    public void Reordenar_PersisteAOrdemManualDentroDoDia()
    {
        var dia = new DateOnly(2026, 10, 12);
        var a = Nova("A", dia);
        var b = Nova("B", dia);
        var c = Nova("C", dia);
        Nova("Ontem", dia.AddDays(-1));

        _repo.Reordenar([a.Id, c.Id, b.Id]);

        Assert.Equal(new[] { a.Id, c.Id, b.Id }, _repo.ListarIdsDoDia(dia));
        Assert.Equal(new[] { "A", "C", "B", "Ontem" }, _repo.Listar(new FiltroAtividades()).Select(x => x.Descricao));

        // Uma nova continua entrando no topo.
        Nova("D", dia);
        Assert.Equal("D", _repo.Listar(new FiltroAtividades())[0].Descricao);
    }

    [Fact]
    public void Atualizar_MudarDeDia_VaiParaOTopoDoNovoDia_MesmoDiaMantemAPosicao()
    {
        var hoje = new DateOnly(2026, 10, 12);
        var ontem = hoje.AddDays(-1);
        var x = Nova("X", ontem);
        var a = Nova("A", hoje);
        var b = Nova("B", hoje);

        _repo.Reordenar([a.Id, b.Id]);
        var salvoA = _repo.Obter(a.Id)!;
        salvoA.Descricao = "A editada";
        _repo.Atualizar(salvoA);
        Assert.Equal(new[] { a.Id, b.Id }, _repo.ListarIdsDoDia(hoje));

        var salvoX = _repo.Obter(x.Id)!;
        salvoX.Data = hoje;
        _repo.Atualizar(salvoX);
        Assert.Equal(new[] { x.Id, a.Id, b.Id }, _repo.ListarIdsDoDia(hoje));
    }

    [Fact]
    public void Restaurar_MantemStatusPrevistoEOrdem()
    {
        var dia = new DateOnly(2026, 10, 12);
        var a = Nova("A", dia);
        var b = Nova("B", dia);
        _repo.Reordenar([a.Id, b.Id]);
        _repo.DefinirStatus([a.Id], StatusAtividade.Executando);
        var copia = _repo.Obter(a.Id)!;

        _repo.Excluir([a.Id]);
        _repo.Restaurar(copia);

        var restaurada = _repo.Obter(a.Id)!;
        Assert.Equal(StatusAtividade.Executando, restaurada.Status);
        Assert.Equal(new[] { a.Id, b.Id }, _repo.ListarIdsDoDia(dia));
    }

    // ---------------- Registrar conclui (tarefa 39) ----------------

    [Fact]
    public void Registrar_Conclui_DesmarcarNaoVolta()
    {
        var a = Nova("A");
        var b = Nova("B");
        _repo.DefinirStatus([a.Id, b.Id], StatusAtividade.Executando);

        _repo.DefinirRegistrado([a.Id, b.Id], true);

        Assert.All(new[] { a.Id, b.Id }, id => Assert.Equal(StatusAtividade.Concluida, _repo.Obter(id)!.Status));

        _repo.DefinirRegistrado([a.Id], false);
        Assert.Equal(StatusAtividade.Concluida, _repo.Obter(a.Id)!.Status);
    }

    [Fact]
    public void JaRegistrada_ComStatusMudadoAMao_NaoVoltaAConcluir()
    {
        var a = Nova("A");
        _repo.DefinirRegistrado([a.Id], true);
        _repo.DefinirStatus([a.Id], StatusAtividade.AFazer);

        _repo.DefinirRegistrado([a.Id], true); // já estava registrada: não é uma "passagem" para registrada

        Assert.Equal(StatusAtividade.AFazer, _repo.Obter(a.Id)!.Status);
    }

    [Fact]
    public void Subtarefas_GravaLeAtualizaERestaura()
    {
        var a = new Atividade
        {
            Data = new DateOnly(2026, 10, 12), TipoId = _reunioes, CicloId = _cicloAtual, Descricao = "Deploy",
            Subtarefas = [new() { Texto = " Build " }, new() { Texto = "Publicar", Concluida = true }, new() { Texto = "  " }],
        };
        _repo.Inserir(a);

        var salvo = _repo.Obter(a.Id)!;
        Assert.Equal(["Build", "Publicar"], salvo.Subtarefas.Select(s => s.Texto));
        Assert.Equal([false, true], salvo.Subtarefas.Select(s => s.Concluida));
        Assert.Single(_repo.Listar(new FiltroAtividades()).Single(x => x.Id == a.Id).Subtarefas, s => s.Concluida);

        salvo.Subtarefas[0].Concluida = true;
        _repo.DefinirSubtarefas(a.Id, salvo.Subtarefas);
        Assert.All(_repo.Obter(a.Id)!.Subtarefas, s => Assert.True(s.Concluida));

        _repo.Excluir([a.Id]);
        _repo.Restaurar(salvo);
        Assert.Equal(2, _repo.Obter(a.Id)!.Subtarefas.Count);

        _repo.DefinirSubtarefas(a.Id, []);
        Assert.Empty(_repo.Obter(a.Id)!.Subtarefas);

        _repo.DefinirObservacoes(a.Id, "Avisar o time");
        Assert.Equal("Avisar o time", _repo.Obter(a.Id)!.Observacoes);
        _repo.DefinirObservacoes(a.Id, "   ");
        Assert.Null(_repo.Obter(a.Id)!.Observacoes);
    }

    private Atividade NovaSemData(string descricao)
    {
        var atividade = new Atividade { Data = null, TipoId = _reunioes, Descricao = descricao, CicloId = _cicloAtual };
        _repo.Inserir(atividade);
        return atividade;
    }

    [Fact]
    public void SemData_GravaNulo_EApareceAntesDosDias()
    {
        Nova("Ontem", data: new DateOnly(2026, 10, 11));
        Nova("Hoje");
        var planejada = NovaSemData("Planejada");

        Assert.Null(_repo.Obter(planejada.Id)!.Data);
        Assert.Equal(["Planejada", "Hoje", "Ontem"], _repo.Listar(new FiltroAtividades()).Select(a => a.Descricao));
    }

    [Fact]
    public void Filtro_SemData_SoAsSemData_OuJuntoComOPeriodo()
    {
        Nova("Ontem", data: new DateOnly(2026, 10, 11));
        Nova("Hoje");
        NovaSemData("Planejada");
        var hoje = new DateOnly(2026, 10, 12);

        Assert.Equal(["Planejada"], _repo.Listar(new FiltroAtividades { SomenteSemData = true }).Select(a => a.Descricao));
        Assert.Equal(["Hoje"], _repo.Listar(new FiltroAtividades { DataInicio = hoje, DataFim = hoje }).Select(a => a.Descricao));
        Assert.Equal(
            ["Planejada", "Hoje"],
            _repo.Listar(new FiltroAtividades { DataInicio = hoje, DataFim = hoje, IncluirSemData = true }).Select(a => a.Descricao));

        // O "ou sem data" não pode escapar dos outros filtros (aqui, o texto).
        Assert.Empty(_repo.Listar(new FiltroAtividades { DataInicio = hoje, DataFim = hoje, IncluirSemData = true, Texto = "Ontem" }));
    }

    [Fact]
    public void SemData_OrdemManualProprios_EDefinirDataLevaParaOTopoDoDia()
    {
        var hoje = new DateOnly(2026, 10, 12);
        var a = NovaSemData("A");
        var b = NovaSemData("B");
        var doDia = Nova("Do dia");

        Assert.Equal([b.Id, a.Id], _repo.ListarIdsDoDia(null)); // nova entra no topo das sem data
        Assert.Equal([doDia.Id], _repo.ListarIdsDoDia(hoje));

        _repo.DefinirData(a.Id, hoje);
        Assert.Equal(hoje, _repo.Obter(a.Id)!.Data);
        Assert.Equal([a.Id, doDia.Id], _repo.ListarIdsDoDia(hoje));

        _repo.DefinirData(doDia.Id, null);
        Assert.Null(_repo.Obter(doDia.Id)!.Data);
        Assert.Equal([doDia.Id, b.Id], _repo.ListarIdsDoDia(null));

        // Editar pelo painel (Atualizar) também move entre "sem data" e um dia.
        var atual = _repo.Obter(b.Id)!;
        atual.Data = hoje;
        _repo.Atualizar(atual);
        Assert.Equal(b.Id, _repo.ListarIdsDoDia(hoje)[0]);
    }
}

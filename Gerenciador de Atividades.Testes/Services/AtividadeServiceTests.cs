using CommunityToolkit.Mvvm.Messaging;
using Gerenciador_de_Atividades.Data.Repositorios;
using Gerenciador_de_Atividades.Models;
using Gerenciador_de_Atividades.Services;
using Gerenciador_de_Atividades.Testes.Infra;

namespace Gerenciador_de_Atividades.Testes.Services;

public class AtividadeServiceTests : IDisposable
{
    private readonly BancoTemporario _bd = new();
    private readonly AtividadeRepositorio _atividades;
    private readonly TipoRepositorio _tipos;
    private readonly ProjetoRepositorio _projetos;
    private readonly AtividadeService _servico;
    private readonly int _cicloAtual;
    private readonly TipoAtividade _implementacao;
    private readonly TipoAtividade _reunioes;
    private readonly int _fsl;

    public AtividadeServiceTests()
    {
        _atividades = new AtividadeRepositorio(_bd.Banco, _bd.Relogio);
        _tipos = new TipoRepositorio(_bd.Banco, _bd.Relogio);
        var ciclos = new CicloService(new CicloRepositorio(_bd.Banco, _bd.Relogio), new WeakReferenceMessenger());
        _projetos = new ProjetoRepositorio(_bd.Banco, _bd.Relogio);
        _servico = new AtividadeService(_atividades, _tipos, _projetos, ciclos, _bd.Relogio);

        _cicloAtual = ciclos.IniciarNovo("Sprint 43").Id;
        _implementacao = _tipos.Listar().Single(t => t.Nome == "Implementação");
        _reunioes = _tipos.Listar().Single(t => t.Nome == "Reuniões");
        _fsl = _projetos.ObterPorSigla("FSL")!.Id;
    }

    public void Dispose() => _bd.Dispose();

    [Fact]
    public void CriarNova_SemHistorico_UsaHojeCicloAtualEPrimeiroTipo()
    {
        var nova = _servico.CriarNova();

        Assert.Equal(new DateOnly(2026, 10, 12), nova.Data);
        Assert.Equal(_cicloAtual, nova.CicloId);
        Assert.Equal("Melhorias", _tipos.Obter(nova.TipoId)!.Nome);
        Assert.Null(nova.ProjetoId);
        Assert.Equal(0, nova.DuracaoSegundos);
        Assert.False(nova.Registrado);
    }

    [Fact]
    public void CriarNova_UsaTipoEProjetoDaUltimaAtividade()
    {
        _servico.Salvar(new Atividade { Data = new DateOnly(2026, 10, 9), TipoId = _implementacao.Id, ProjetoId = _fsl, CicloId = _cicloAtual, Descricao = "FSL-1 – Tela" });

        var nova = _servico.CriarNova();

        Assert.Equal(_implementacao.Id, nova.TipoId);
        Assert.Equal(_fsl, nova.ProjetoId);
    }

    [Fact]
    public void CriarNova_UltimoTipoSemProjeto_NaoHerdaProjeto()
    {
        _servico.Salvar(new Atividade { Data = new DateOnly(2026, 10, 9), TipoId = _reunioes.Id, CicloId = _cicloAtual, Descricao = "Daily" });

        var nova = _servico.CriarNova();

        Assert.Equal(_reunioes.Id, nova.TipoId);
        Assert.Null(nova.ProjetoId);
    }

    [Fact]
    public void Validar_DescricaoVazia()
    {
        var erro = _servico.Validar(new Atividade { TipoId = _reunioes.Id, CicloId = _cicloAtual, Descricao = "  " });

        Assert.Contains("descrição", erro);
    }

    [Fact]
    public void Validar_ImplementacaoSemProjeto()
    {
        var erro = _servico.Validar(new Atividade { TipoId = _implementacao.Id, CicloId = _cicloAtual, Descricao = "FSL-1" });

        Assert.Contains("exige um projeto", erro);
    }

    [Fact]
    public void Validar_SemCiclo()
    {
        Assert.NotNull(_servico.Validar(new Atividade { TipoId = _reunioes.Id, CicloId = 0, Descricao = "Daily" }));
    }

    [Fact]
    public void Salvar_TipoSemProjeto_DescartaProjetoInformado()
    {
        var salva = _servico.Salvar(new Atividade { Data = new DateOnly(2026, 10, 12), TipoId = _reunioes.Id, ProjetoId = _fsl, CicloId = _cicloAtual, Descricao = " Daily " });

        var lida = _atividades.Obter(salva.Id)!;
        Assert.Null(lida.ProjetoId);
        Assert.Equal("Daily", lida.Descricao);
    }

    [Fact]
    public void Salvar_ImplementacaoSemProjeto_Falha()
    {
        Assert.Throws<InvalidOperationException>(() =>
            _servico.Salvar(new Atividade { Data = new DateOnly(2026, 10, 12), TipoId = _implementacao.Id, CicloId = _cicloAtual, Descricao = "FSL-1" }));
    }

    [Fact]
    public void Salvar_Registrada_GravaDataDeRegistro_EDesmarcarLimpa()
    {
        var atividade = _servico.Salvar(new Atividade { Data = new DateOnly(2026, 10, 12), TipoId = _reunioes.Id, CicloId = _cicloAtual, Descricao = "Daily", Registrado = true });
        Assert.Equal(new DateTime(2026, 10, 12, 9, 30, 0), _atividades.Obter(atividade.Id)!.DataRegistro);

        atividade.Registrado = false;
        _servico.Salvar(atividade);
        Assert.Null(_atividades.Obter(atividade.Id)!.DataRegistro);
    }

    [Fact]
    public void Salvar_Edicao_Atualiza()
    {
        var atividade = _servico.Salvar(new Atividade { Data = new DateOnly(2026, 10, 12), TipoId = _reunioes.Id, CicloId = _cicloAtual, Descricao = "Daily", DuracaoSegundos = 900 });

        atividade.DuracaoSegundos = 1800;
        _servico.Salvar(atividade);

        Assert.Equal(1800, _atividades.Obter(atividade.Id)!.DuracaoSegundos);
        Assert.Single(_atividades.Listar(new FiltroAtividades()));
    }

    [Fact]
    public void CopiaParaHoje_CopiaDescricaoTipoProjeto_ZeraTempoENaoRegistrada()
    {
        var origem = _servico.Salvar(new Atividade
        {
            Data = new DateOnly(2026, 10, 9),
            TipoId = _implementacao.Id,
            ProjetoId = _fsl,
            CicloId = _cicloAtual,
            Descricao = "FSL-1 – Tela",
            Observacoes = "obs",
            DuracaoSegundos = 3600,
            Registrado = true,
        });

        var copia = _servico.CriarCopiaParaHoje(origem, out var aviso);

        Assert.Null(aviso);
        Assert.Equal(0, copia.Id);
        Assert.Equal(new DateOnly(2026, 10, 12), copia.Data);
        Assert.Equal("FSL-1 – Tela", copia.Descricao);
        Assert.Equal("obs", copia.Observacoes);
        Assert.Equal(_implementacao.Id, copia.TipoId);
        Assert.Equal(_fsl, copia.ProjetoId);
        Assert.Equal(_cicloAtual, copia.CicloId);
        Assert.Equal(0, copia.DuracaoSegundos);
        Assert.False(copia.Registrado);
        Assert.Null(copia.DataRegistro);
    }

    [Fact]
    public void CopiaParaHoje_TipoDesativado_AvisaENaoCopiaOTipo()
    {
        var origem = _servico.Salvar(new Atividade { Data = new DateOnly(2026, 10, 9), TipoId = _reunioes.Id, CicloId = _cicloAtual, Descricao = "Daily" });
        _reunioes.Ativo = false;
        _tipos.Atualizar(_reunioes);

        var copia = _servico.CriarCopiaParaHoje(origem, out var aviso);

        Assert.NotNull(aviso);
        Assert.NotEqual(_reunioes.Id, copia.TipoId);
    }

    [Fact]
    public void CopiaParaHoje_ProjetoDesativado_AvisaELimpaProjeto()
    {
        var origem = _servico.Salvar(new Atividade { Data = new DateOnly(2026, 10, 9), TipoId = _implementacao.Id, ProjetoId = _fsl, CicloId = _cicloAtual, Descricao = "FSL-1" });
        var fsl = _projetos.Obter(_fsl)!;
        fsl.Ativo = false;
        _projetos.Atualizar(fsl);

        var copia = _servico.CriarCopiaParaHoje(origem, out var aviso);

        Assert.Contains("FalconSL", aviso);
        Assert.Null(copia.ProjetoId);
    }

    [Fact]
    public void CopiaParaHoje_CopiaOTempoPrevisto_ENasceAFazer()
    {
        var origem = _servico.Salvar(new Atividade
        {
            Data = new DateOnly(2026, 10, 9),
            TipoId = _reunioes.Id,
            CicloId = _cicloAtual,
            Descricao = "Refinamento",
            DuracaoSegundos = 3600,
            TempoPrevistoSegundos = 5400,
            Status = StatusAtividade.Concluida,
        });

        var copia = _servico.CriarCopiaParaHoje(origem, out _);

        Assert.Equal(5400, copia.TempoPrevistoSegundos);
        Assert.Equal(StatusAtividade.AFazer, copia.Status);
    }

    [Fact]
    public void CriarNova_NasceAFazer()
    {
        Assert.Equal(StatusAtividade.AFazer, _servico.CriarNova().Status);
    }

    [Fact]
    public void Validar_TempoPrevistoNegativo_EhInvalido()
    {
        var atividade = new Atividade { Data = new DateOnly(2026, 10, 12), TipoId = _reunioes.Id, CicloId = _cicloAtual, Descricao = "Daily", TempoPrevistoSegundos = -1 };

        Assert.Equal("Tempo previsto inválido.", _servico.Validar(atividade));

        atividade.TempoPrevistoSegundos = null;
        Assert.Null(_servico.Validar(atividade));
    }

    // ---------------- Registrar conclui (tarefa 39) ----------------

    [Fact]
    public void Salvar_NovaJaRegistrada_NasceConcluida()
    {
        var atividade = _servico.Salvar(new Atividade { Data = new DateOnly(2026, 10, 12), TipoId = _reunioes.Id, CicloId = _cicloAtual, Descricao = "Daily", Registrado = true });

        Assert.Equal(StatusAtividade.Concluida, _atividades.Obter(atividade.Id)!.Status);
    }

    [Fact]
    public void Salvar_MarcandoRegistrada_Conclui_JaRegistradaRespeitaOStatusEscolhido()
    {
        var atividade = _servico.Salvar(new Atividade { Data = new DateOnly(2026, 10, 12), TipoId = _reunioes.Id, CicloId = _cicloAtual, Descricao = "Daily" });
        Assert.Equal(StatusAtividade.AFazer, _atividades.Obter(atividade.Id)!.Status);

        atividade.Registrado = true;
        _servico.Salvar(atividade);
        Assert.Equal(StatusAtividade.Concluida, _atividades.Obter(atividade.Id)!.Status);

        // Já registrada: o usuário pode voltar o status à mão.
        atividade.Status = StatusAtividade.Executando;
        _servico.Salvar(atividade);
        Assert.Equal(StatusAtividade.Executando, _atividades.Obter(atividade.Id)!.Status);
    }

    // ---------------- Cópia para outra data (tarefa 40) ----------------

    [Fact]
    public void CriarCopia_ParaOutraData_ZeraTempoEUsaAData()
    {
        var origem = _servico.Salvar(new Atividade { Data = new DateOnly(2026, 10, 9), TipoId = _reunioes.Id, CicloId = _cicloAtual, Descricao = "Daily", DuracaoSegundos = 900, Registrado = true, TempoPrevistoSegundos = 600 });

        var copia = _servico.CriarCopia(origem, new DateOnly(2026, 10, 14), out var aviso);

        Assert.Null(aviso);
        Assert.Equal(new DateOnly(2026, 10, 14), copia.Data);
        Assert.Equal(0, copia.DuracaoSegundos);
        Assert.False(copia.Registrado);
        Assert.Equal(StatusAtividade.AFazer, copia.Status);
        Assert.Equal(600, copia.TempoPrevistoSegundos);
        Assert.Equal("Daily", copia.Descricao);
    }

    [Fact]
    public void Copia_SubtarefasSoComOpcao_EVemDesmarcadas()
    {
        var origem = _servico.Salvar(new Atividade
        {
            Data = new DateOnly(2026, 10, 9), TipoId = _reunioes.Id, CicloId = _cicloAtual, Descricao = "Deploy",
            Subtarefas = [new() { Texto = "Build", Concluida = true }, new() { Texto = "Publicar" }],
        });

        Assert.Empty(_servico.CriarCopiaParaHoje(origem, out _).Subtarefas);

        var copia = _servico.CriarCopiaParaHoje(origem, out _, comSubtarefas: true);
        Assert.Equal(["Build", "Publicar"], copia.Subtarefas.Select(s => s.Texto));
        Assert.All(copia.Subtarefas, s => Assert.False(s.Concluida));
        Assert.True(origem.Subtarefas[0].Concluida); // a original não muda
    }

    [Fact]
    public void Salvar_SemData_EhValido_ERepetirHojeDaDataDeHoje()
    {
        var planejada = _servico.Salvar(new Atividade { Data = null, TipoId = _reunioes.Id, CicloId = _cicloAtual, Descricao = "Planejar treinamento" });

        Assert.Null(_servico.Validar(planejada));
        Assert.Null(_atividades.Obter(planejada.Id)!.Data);
        Assert.Equal(new DateOnly(2026, 10, 12), _servico.CriarCopiaParaHoje(planejada, out _).Data);
        Assert.Null(_servico.CriarCopia(planejada, null, out _).Data);
    }
}

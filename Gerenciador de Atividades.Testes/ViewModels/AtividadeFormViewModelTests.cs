using Gerenciador_de_Atividades.Models;
using Gerenciador_de_Atividades.ViewModels;

namespace Gerenciador_de_Atividades.Testes.ViewModels;

public class AtividadeFormViewModelTests
{
    private static readonly TipoAtividade Implementacao = new() { Id = 3, Nome = "Implementação", ExigeProjeto = true };
    private static readonly TipoAtividade Reunioes = new() { Id = 4, Nome = "Reuniões" };
    private static readonly TipoAtividade Antigo = new() { Id = 9, Nome = "Antigo", Ativo = false };
    private static readonly Projeto Fsl = new() { Id = 2, Nome = "FalconSL", Sigla = "FSL" };
    private static readonly Ciclo Sprint = new() { Id = 1, Nome = "Sprint 43", Atual = true };

    private static AtividadeFormViewModel Criar(Atividade? atividade = null, IReadOnlyList<Atividade>? sugestoes = null) => new(
        atividade ?? new Atividade { Data = new DateOnly(2026, 10, 12), TipoId = Reunioes.Id, CicloId = Sprint.Id },
        [Implementacao, Reunioes, Antigo],
        [Fsl],
        [Sprint],
        sugestoes ?? []);

    [Fact]
    public void Novo_CarregaPadroesSemMarcarComoAlterado()
    {
        var f = Criar();

        Assert.True(f.EhNova);
        Assert.Equal(Reunioes, f.Tipo);
        Assert.Equal(Sprint, f.Ciclo);
        Assert.Equal("00:00:00", f.TempoTexto);
        Assert.Equal("0", f.MinutosTexto);
        Assert.False(f.ProjetoHabilitado);
        Assert.False(f.Alterado);
    }

    [Fact]
    public void TiposInativos_NaoAparecem_ExcetoSeJaForemDaAtividade()
    {
        Assert.DoesNotContain(Antigo, Criar().Tipos);
        Assert.Contains(Antigo, Criar(new Atividade { Id = 5, TipoId = Antigo.Id, CicloId = 1, Data = new DateOnly(2026, 1, 1) }).Tipos);
    }

    [Theory]
    [InlineData("4h 32m", "04:32:00", "272")]
    [InlineData("4:32", "04:32:00", "272")]
    [InlineData("1,5h", "01:30:00", "90")]
    [InlineData("272", "04:32:00", "272")]
    public void DigitarTempo_AtualizaMinutos(string digitado, string tempoEsperado, string minutosEsperados)
    {
        var f = Criar();

        f.TempoTexto = digitado;

        Assert.Equal(tempoEsperado, f.TempoTexto);
        Assert.Equal(minutosEsperados, f.MinutosTexto);
        Assert.Null(f.ErroTempo);
        Assert.True(f.Alterado);
    }

    [Fact]
    public void DigitarMinutos_AtualizaTempo()
    {
        var f = Criar();

        f.MinutosTexto = "272";

        Assert.Equal("04:32:00", f.TempoTexto);
        Assert.Equal(16320, f.DuracaoSegundos);
    }

    [Fact]
    public void TempoInvalido_MostraErroEMantemDuracaoAnterior()
    {
        var f = Criar(new Atividade { Data = new DateOnly(2026, 10, 12), TipoId = Reunioes.Id, CicloId = 1, DuracaoSegundos = 600 });

        f.TempoTexto = "abc";

        Assert.NotNull(f.ErroTempo);
        Assert.Equal(600, f.DuracaoSegundos);
        Assert.False(f.Validar());
    }

    [Fact]
    public void TipoQueExigeProjeto_HabilitaProjeto_ETrocarParaOutroTipoLimpa()
    {
        var f = Criar();

        f.Tipo = Implementacao;
        Assert.True(f.ProjetoHabilitado);
        f.Projeto = Fsl;

        f.Tipo = Reunioes;
        Assert.False(f.ProjetoHabilitado);
        Assert.Null(f.Projeto);
    }

    [Fact]
    public void Validar_ImplementacaoSemProjeto_Falha()
    {
        var f = Criar();
        f.Descricao = "Tela de login"; // sem código de card: nada é detectado
        f.Tipo = Implementacao;

        Assert.False(f.Validar());
        Assert.Contains("exige um projeto", f.Erro);

        f.Projeto = Fsl;
        Assert.True(f.Validar());
    }

    [Fact]
    public void Validar_SemDescricao_Falha()
    {
        var f = Criar();

        Assert.False(f.Validar());
        Assert.NotNull(f.Erro);
    }

    [Fact]
    public void AplicarSugestao_UsaTipoEProjetoDaAtividadeAnterior()
    {
        var f = Criar();

        f.AplicarSugestao(new Atividade { TipoId = Implementacao.Id, ProjetoId = Fsl.Id, Descricao = "FSL-1 – Tela" });

        Assert.Equal(Implementacao, f.Tipo);
        Assert.Equal(Fsl, f.Projeto);
    }

    [Fact]
    public void CriarAtividade_MontaComOsCamposDoFormulario()
    {
        var f = Criar();
        f.Descricao = "  Daily  ";
        f.TempoTexto = "15m";
        f.Observacoes = "  ";

        var a = f.CriarAtividade();

        Assert.Equal("Daily", a.Descricao);
        Assert.Equal(900, a.DuracaoSegundos);
        Assert.Equal(Reunioes.Id, a.TipoId);
        Assert.Null(a.ProjetoId);
        Assert.Equal(new DateOnly(2026, 10, 12), a.Data);
        Assert.Null(a.Observacoes);
    }

    [Fact]
    public void DigitarCodigoDoCard_SelecionaProjetoETipoImplementacao()
    {
        var f = Criar(); // começa como Reuniões

        f.Descricao = "FSL-123 – Ajuste";

        Assert.Equal(Implementacao, f.Tipo);
        Assert.Equal(Fsl, f.Projeto);
    }

    [Fact]
    public void ProjetoEscolhidoManualmente_NaoEhSobrescritoPelaDeteccao()
    {
        var outro = new Projeto { Id = 7, Nome = "Outro", Sigla = "OUT" };
        var f = new AtividadeFormViewModel(
            new Atividade { Data = new DateOnly(2026, 10, 12), TipoId = Implementacao.Id, CicloId = Sprint.Id },
            [Implementacao, Reunioes],
            [Fsl, outro],
            [Sprint],
            []);

        f.Projeto = outro;
        f.Descricao = "FSL-123 – Ajuste";

        Assert.Equal(outro, f.Projeto);
    }

    [Fact]
    public void CompletarCodigo_AoSairDaDescricao()
    {
        var f = Criar();
        f.Tipo = Implementacao;
        f.Projeto = Fsl;
        f.Descricao = "123 Ajuste login";

        f.CompletarCodigoDaDescricao();

        Assert.Equal("FSL-123 – Ajuste login", f.Descricao);
    }

    [Fact]
    public void Validar_TambemCompletaOCodigo()
    {
        var f = Criar();
        f.Tipo = Implementacao;
        f.Projeto = Fsl;
        f.Descricao = "123";

        Assert.True(f.Validar());
        Assert.Equal("FSL-123", f.CriarAtividade().Descricao);
    }

    // ---------------- Tempo previsto e status (tarefas 34 e 35) ----------------

    [Theory]
    [InlineData("2h", 7200, "02:00:00")]
    [InlineData("1:30", 5400, "01:30:00")]
    [InlineData("90", 5400, "01:30:00")]
    public void TempoPrevisto_InterpretaEFormata(string digitado, int segundos, string formatado)
    {
        var f = Criar();

        f.TempoPrevistoTexto = digitado;

        Assert.Equal(segundos, f.TempoPrevistoSegundos);
        Assert.Equal(formatado, f.TempoPrevistoTexto);
        Assert.Null(f.ErroPrevisto);
        Assert.Equal(segundos, f.CriarAtividade().TempoPrevistoSegundos);
    }

    [Fact]
    public void TempoPrevisto_VazioEhSemPrevisao_InvalidoMostraErro()
    {
        var f = Criar(new Atividade { Data = new DateOnly(2026, 10, 12), TipoId = Reunioes.Id, CicloId = Sprint.Id, Descricao = "Daily", TempoPrevistoSegundos = 3600 });
        Assert.Equal("01:00:00", f.TempoPrevistoTexto);

        f.TempoPrevistoTexto = "  ";
        Assert.Null(f.TempoPrevistoSegundos);
        Assert.Null(f.CriarAtividade().TempoPrevistoSegundos);

        f.TempoPrevistoTexto = "abc";
        Assert.NotNull(f.ErroPrevisto);
        Assert.False(f.Validar());
    }

    [Fact]
    public void Nova_ComTempoViraConcluida_SemTempoVoltaAFazer()
    {
        var f = Criar();
        Assert.Equal(StatusAtividade.AFazer, f.Status);

        f.TempoTexto = "30m";
        Assert.Equal(StatusAtividade.Concluida, f.Status);

        f.TempoTexto = "0";
        Assert.Equal(StatusAtividade.AFazer, f.Status);
    }

    [Fact]
    public void Nova_StatusEscolhidoAMao_NaoMudaMaisPeloTempo()
    {
        var f = Criar();

        f.Status = StatusAtividade.Executando;
        f.TempoTexto = "30m";

        Assert.Equal(StatusAtividade.Executando, f.Status);
        Assert.Equal(StatusAtividade.Executando, f.CriarAtividade().Status);
    }

    [Fact]
    public void Edicao_MudarTempo_NaoAlteraStatus_EPreservaOrdem()
    {
        var f = Criar(new Atividade { Id = 7, Data = new DateOnly(2026, 10, 12), TipoId = Reunioes.Id, CicloId = Sprint.Id, Descricao = "Daily", Status = StatusAtividade.AFazer, Ordem = -3 });

        f.TempoTexto = "1h";

        Assert.Equal(StatusAtividade.AFazer, f.Status);
        Assert.Equal(-3, f.CriarAtividade().Ordem);
    }

    // ---------------- Registrar conclui (tarefa 39) ----------------

    [Fact]
    public void MarcarJaRegistrada_TrocaParaConcluida_DesmarcarNaoVolta()
    {
        var f = Criar(new Atividade { Id = 3, Data = new DateOnly(2026, 10, 12), TipoId = Reunioes.Id, CicloId = Sprint.Id, Descricao = "Daily", Status = StatusAtividade.Executando });

        f.Registrado = true;
        Assert.Equal(StatusAtividade.Concluida, f.Status);

        f.Registrado = false;
        Assert.Equal(StatusAtividade.Concluida, f.Status);
    }

    [Fact]
    public void Nova_Registrada_NaoVoltaParaAFazerAoZerarOTempo()
    {
        var f = Criar();

        f.Registrado = true;
        f.TempoTexto = "0";

        Assert.Equal(StatusAtividade.Concluida, f.Status);
    }
}

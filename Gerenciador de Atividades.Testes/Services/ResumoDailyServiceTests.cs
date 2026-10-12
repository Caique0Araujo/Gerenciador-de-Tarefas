using CommunityToolkit.Mvvm.Messaging;
using Gerenciador_de_Atividades.Data.Repositorios;
using Gerenciador_de_Atividades.Models;
using Gerenciador_de_Atividades.Services;
using Gerenciador_de_Atividades.Testes.Infra;

namespace Gerenciador_de_Atividades.Testes.Services;

public class ResumoDailyServiceTests : IDisposable
{
    private static readonly IReadOnlySet<DayOfWeek> SegASex = ResumoDailyService.LerDiasUteis("1,2,3,4,5");
    private static readonly DateOnly Segunda = new(2026, 10, 12);
    private static readonly DateOnly Sexta = new(2026, 10, 9);

    private readonly BancoTemporario _bd = new();
    private readonly AtividadeRepositorio _atividades;
    private readonly ConfiguracaoRepositorio _configuracoes;
    private readonly ResumoDailyService _servico;
    private readonly int _ciclo;
    private readonly int _implementacao;
    private readonly int _reunioes;
    private readonly int _fsl;

    public ResumoDailyServiceTests()
    {
        _atividades = new AtividadeRepositorio(_bd.Banco, _bd.Relogio);
        _configuracoes = new ConfiguracaoRepositorio(_bd.Banco, _bd.Relogio);
        _servico = new ResumoDailyService(_atividades, new AgrupamentoService(), _configuracoes);

        _ciclo = new CicloService(new CicloRepositorio(_bd.Banco, _bd.Relogio), new WeakReferenceMessenger()).IniciarNovo("Sprint 43").Id;
        var tipos = new TipoRepositorio(_bd.Banco, _bd.Relogio).Listar();
        _implementacao = tipos.Single(t => t.Nome == "Implementação").Id;
        _reunioes = tipos.Single(t => t.Nome == "Reuniões").Id;
        _fsl = new ProjetoRepositorio(_bd.Banco, _bd.Relogio).ObterPorSigla("FSL")!.Id;
    }

    public void Dispose() => _bd.Dispose();

    private void Lancar(DateOnly data, string descricao, int segundos, bool card = false) =>
        _atividades.Inserir(new Atividade
        {
            Data = data,
            TipoId = card ? _implementacao : _reunioes,
            ProjetoId = card ? _fsl : null,
            CicloId = _ciclo,
            Descricao = descricao,
            DuracaoSegundos = segundos,
        });

    [Theory]
    [InlineData("2026-10-12", "2026-10-09")] // segunda → sexta
    [InlineData("2026-10-13", "2026-10-12")] // terça → segunda
    [InlineData("2026-10-11", "2026-10-09")] // domingo → sexta
    public void DiaUtilAnterior_SegundaASexta(string daily, string esperado)
    {
        Assert.Equal(DateOnly.Parse(esperado), ResumoDailyService.DiaUtilAnterior(DateOnly.Parse(daily), SegASex));
    }

    [Fact]
    public void DiaUtilAnterior_SemSexta_SegundaPegaQuinta()
    {
        var segAQui = ResumoDailyService.LerDiasUteis("1,2,3,4");

        Assert.Equal(new DateOnly(2026, 10, 8), ResumoDailyService.DiaUtilAnterior(Segunda, segAQui));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("abc")]
    public void LerDiasUteis_InvalidoUsaSegundaASexta(string? valor)
    {
        Assert.Equal(5, ResumoDailyService.LerDiasUteis(valor).Count);
    }

    [Fact]
    public void NaSegunda_ResumeSexta_AgrupandoESomando()
    {
        Lancar(Sexta, "FSL-123 – Ajuste na tela de login", 3600, card: true);
        Lancar(Sexta, "FSL-123 – Ajuste na tela de login", 5400, card: true);
        Lancar(Sexta, "Daily", 900);
        Lancar(Segunda.AddDays(-4), "Não deve aparecer (quinta)", 600);

        var resultado = _servico.Gerar(new OpcoesResumoDaily(Segunda, IncluirHoje: false));

        Assert.Equal(Sexta, resultado.DiaResumido);
        Assert.Equal(2, resultado.QuantidadeGrupos);
        Assert.Equal(
            "Ontem (sex, 09/10):\n• FSL-123 – Ajuste na tela de login (02:30)\n• Daily (00:15)".Replace("\n", Environment.NewLine),
            resultado.Texto);
    }

    [Fact]
    public void SemTempos_EComSecaoHoje()
    {
        Lancar(Sexta, "Daily", 900);
        Lancar(Segunda, "FSL-123 – Continuar ajuste", 600, card: true);

        var resultado = _servico.Gerar(new OpcoesResumoDaily(Segunda, IncluirTempos: false, IncluirHoje: true));

        Assert.Equal(
            "Ontem (sex, 09/10):\n• Daily\nHoje:\n• FSL-123 – Continuar ajuste".Replace("\n", Environment.NewLine),
            resultado.Texto);
    }

    [Fact]
    public void DiaSemAtividades_InformaUltimoDiaComLancamentos()
    {
        Lancar(new DateOnly(2026, 10, 7), "Daily", 900);

        var resultado = _servico.Gerar(new OpcoesResumoDaily(Segunda, IncluirHoje: false));

        Assert.Equal(0, resultado.QuantidadeGrupos);
        Assert.Equal(new DateOnly(2026, 10, 7), resultado.UltimoDiaComLancamentos);

        var forcado = _servico.Gerar(new OpcoesResumoDaily(Segunda, IncluirHoje: false, DiaResumidoForcado: resultado.UltimoDiaComLancamentos));
        Assert.Equal(1, forcado.QuantidadeGrupos);
        Assert.StartsWith("Em qua, 07/10", forcado.Texto); // mais de 4 dias antes da daily: não chama de "Ontem"
    }

    [Fact]
    public void DiasUteisDaConfiguracao_SaoUsados()
    {
        _configuracoes.Definir(ChavesConfiguracao.DiasUteis, "1,2,3,4");
        Lancar(new DateOnly(2026, 10, 8), "Quinta", 900);

        var resultado = _servico.Gerar(new OpcoesResumoDaily(Segunda, IncluirHoje: false));

        Assert.Equal(new DateOnly(2026, 10, 8), resultado.DiaResumido);
    }
}

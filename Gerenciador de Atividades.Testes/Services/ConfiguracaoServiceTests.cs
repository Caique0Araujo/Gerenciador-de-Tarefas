using Gerenciador_de_Atividades.Data.Repositorios;
using Gerenciador_de_Atividades.Services;
using Gerenciador_de_Atividades.Testes.Infra;

namespace Gerenciador_de_Atividades.Testes.Services;

public class ConfiguracaoServiceTests : IDisposable
{
    private readonly BancoTemporario _bd = new();
    private readonly ConfiguracaoService _servico;

    public ConfiguracaoServiceTests()
    {
        _servico = new ConfiguracaoService(new ConfiguracaoRepositorio(_bd.Banco, _bd.Relogio));
    }

    public void Dispose() => _bd.Dispose();

    [Fact]
    public void Padroes()
    {
        Assert.Equal(TemaApp.Sistema, _servico.Tema);
        Assert.Equal(5, _servico.DiasUteis.Count);
        Assert.Equal(AgrupamentoService.PadraoCodigoPadrao, _servico.PadraoCodigoCard);
        Assert.True(_servico.ResumoIncluirTempos);
        Assert.True(_servico.ResumoIncluirHoje);
        Assert.False(_servico.FecharParaBandeja);
        Assert.False(_servico.HoraLimiteCronometroAtiva);
        Assert.Equal(new TimeOnly(18, 0), _servico.HoraLimiteCronometro);
        Assert.True(_servico.HoraLimiteCronometroPerguntar);
    }

    [Fact]
    public void HoraLimiteCronometro_GravaELe()
    {
        _servico.HoraLimiteCronometroAtiva = true;
        _servico.HoraLimiteCronometro = new TimeOnly(17, 45);
        _servico.HoraLimiteCronometroPerguntar = false;

        Assert.True(_servico.HoraLimiteCronometroAtiva);
        Assert.Equal(new TimeOnly(17, 45), _servico.HoraLimiteCronometro);
        Assert.False(_servico.HoraLimiteCronometroPerguntar);
    }

    [Fact]
    public void FecharParaBandeja_GravaELe()
    {
        _servico.FecharParaBandeja = true;
        Assert.True(_servico.FecharParaBandeja);

        _servico.FecharParaBandeja = false;
        Assert.False(_servico.FecharParaBandeja);
    }

    [Fact]
    public void GravaELeTodosOsValores()
    {
        _servico.Tema = TemaApp.Escuro;
        _servico.DiasUteis = new HashSet<DayOfWeek> { DayOfWeek.Monday, DayOfWeek.Thursday };
        _servico.PadraoCodigoCard = @"#\d+";
        _servico.ResumoIncluirTempos = false;
        _servico.ResumoIncluirHoje = false;

        Assert.Equal(TemaApp.Escuro, _servico.Tema);
        Assert.Equal(new[] { DayOfWeek.Monday, DayOfWeek.Thursday }, _servico.DiasUteis.Order());
        Assert.Equal(@"#\d+", _servico.PadraoCodigoCard);
        Assert.False(_servico.ResumoIncluirTempos);
        Assert.False(_servico.ResumoIncluirHoje);
    }

    [Fact]
    public void PadraoInvalido_ERecusado()
    {
        Assert.Throws<InvalidOperationException>(() => _servico.PadraoCodigoCard = "([");
        Assert.Equal(AgrupamentoService.PadraoCodigoPadrao, _servico.PadraoCodigoCard);
    }

    [Fact]
    public void NenhumDiaUtil_ERecusado()
    {
        Assert.Throws<InvalidOperationException>(() => _servico.DiasUteis = new HashSet<DayOfWeek>());
    }

    [Fact]
    public void VisualizacaoEAgrupamentoDoQuadro_PadraoEGravacao()
    {
        Assert.Equal(VisualizacaoAtividades.Lista, _servico.Visualizacao);
        Assert.Equal(AgrupamentoQuadro.Status, _servico.AgrupamentoDoQuadro);

        _servico.Visualizacao = VisualizacaoAtividades.Quadro;
        _servico.AgrupamentoDoQuadro = AgrupamentoQuadro.Dia;

        Assert.Equal(VisualizacaoAtividades.Quadro, _servico.Visualizacao);
        Assert.Equal(AgrupamentoQuadro.Dia, _servico.AgrupamentoDoQuadro);
    }

    [Fact]
    public void FiltrosNaBarra_PadraoPeriodo_GravaELeInclusiveVazio()
    {
        Assert.Equal(new[] { FiltroBarra.Periodo }, _servico.FiltrosNaBarra);

        _servico.FiltrosNaBarra = new HashSet<FiltroBarra> { FiltroBarra.Status, FiltroBarra.Ciclo };
        Assert.True(_servico.FiltrosNaBarra.SetEquals(new[] { FiltroBarra.Ciclo, FiltroBarra.Status }));

        _servico.FiltrosNaBarra = new HashSet<FiltroBarra>();
        Assert.Empty(_servico.FiltrosNaBarra);
    }
}

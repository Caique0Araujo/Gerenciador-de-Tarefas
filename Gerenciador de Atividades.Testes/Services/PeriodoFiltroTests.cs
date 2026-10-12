using Gerenciador_de_Atividades.Services;

namespace Gerenciador_de_Atividades.Testes.Services;

public class PeriodoFiltroTests
{
    private static readonly DateOnly Segunda = new(2026, 10, 12);
    private static readonly DateOnly Domingo = new(2026, 10, 18);

    [Theory]
    [InlineData(Periodo.Hoje, "2026-10-12", "2026-10-12")]
    [InlineData(Periodo.Ontem, "2026-10-11", "2026-10-11")]
    [InlineData(Periodo.EstaSemana, "2026-10-12", "2026-10-18")]
    [InlineData(Periodo.SemanaPassada, "2026-10-05", "2026-10-11")]
    [InlineData(Periodo.EsteMes, "2026-10-01", "2026-10-31")]
    [InlineData(Periodo.MesPassado, "2026-09-01", "2026-09-30")]
    public void Calcular_NumaSegunda(Periodo periodo, string inicio, string fim)
    {
        var (i, f) = PeriodoFiltro.Calcular(periodo, Segunda);

        Assert.Equal(DateOnly.Parse(inicio), i);
        Assert.Equal(DateOnly.Parse(fim), f);
    }

    [Fact]
    public void EstaSemana_NoDomingo_ComecaNaSegundaAnterior()
    {
        var (inicio, fim) = PeriodoFiltro.Calcular(Periodo.EstaSemana, Domingo);

        Assert.Equal(Segunda, inicio);
        Assert.Equal(Domingo, fim);
    }

    [Fact]
    public void MesPassado_EmJaneiro_VaiParaDezembro()
    {
        var (inicio, fim) = PeriodoFiltro.Calcular(Periodo.MesPassado, new DateOnly(2027, 1, 15));

        Assert.Equal(new DateOnly(2026, 12, 1), inicio);
        Assert.Equal(new DateOnly(2026, 12, 31), fim);
    }

    [Theory]
    [InlineData(Periodo.Todos)]
    [InlineData(Periodo.Personalizado)]
    public void SemDatas(Periodo periodo)
    {
        var (inicio, fim) = PeriodoFiltro.Calcular(periodo, Segunda);

        Assert.Null(inicio);
        Assert.Null(fim);
    }
}
